using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQMS.Data;
using SQMS.Models;
using SQMS.Services;
using SQMS.ViewModels;

namespace SQMS.Controllers;

[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly AuthService _auth;

    public AdminController(ApplicationDbContext db, AuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    // ------------------------------------------------------------------ Dashboard

    public async Task<IActionResult> Dashboard()
    {
        var all = _db.Queries.AsNoTracking();
        var weekAgo = DateTime.UtcNow.AddDays(-7);

        var statusCounts = await all.GroupBy(q => q.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();

        var byDepartment = await all.Where(q => q.DepartmentId != null)
            .GroupBy(q => q.Department == null ? "Unrouted" : q.Department.Name)
            .Select(g => new CountRow { Label = g.Key, Count = g.Count() })
            .OrderByDescending(r => r.Count).ToListAsync();

        // Recent activity = latest replies and notes, plus the queries themselves.
        var latestQueries = await all.OrderByDescending(q => q.CreatedOn).Take(5)
            .Select(q => new ActivityRow
            {
                QueryId = q.Id,
                Reference = "",
                Event = "New query submitted: " + q.Title,
                Department = q.Department == null ? "Unrouted" : q.Department.Name,
                Actor = q.Student!.FullName,
                When = q.CreatedOn
            }).ToListAsync();

        var latestReplies = await _db.QueryResponses.AsNoTracking()
            .Where(r => !r.IsInternalNote)
            .OrderByDescending(r => r.CreatedOn).Take(5)
            .Select(r => new ActivityRow
            {
                QueryId = r.QueryId,
                Reference = "",
                Event = "Reply posted on " + r.Query!.Title,
                Department = r.Query.Department == null ? "Unrouted" : r.Query.Department.Name,
                Actor = r.Responder!.FullName,
                When = r.CreatedOn
            }).ToListAsync();

        var recent = latestQueries.Concat(latestReplies).OrderByDescending(a => a.When).Take(6).ToList();
        var createdOn = await all.Where(q => recent.Select(r => r.QueryId).Contains(q.Id))
            .Select(q => new { q.Id, q.CreatedOn }).ToListAsync();
        foreach (var row in recent)
        {
            var created = createdOn.First(c => c.Id == row.QueryId).CreatedOn;
            row.Reference = UiHelpers.Reference(row.QueryId, created);
        }

        var model = new AdminDashboardViewModel
        {
            Total = statusCounts.Sum(s => s.Count),
            NewThisWeek = await all.CountAsync(q => q.CreatedOn >= weekAgo),
            // Always list all five statuses, even when a count is zero.
            ByStatus = Enum.GetValues<QueryStatus>().Select(s => new CountRow
            {
                Label = s.Label(),
                Status = s,
                Count = statusCounts.FirstOrDefault(c => c.Status == s)?.Count ?? 0
            }).ToList(),
            ByDepartment = byDepartment,
            Recent = recent
        };
        return View(model);
    }

    // ------------------------------------------------------------------ All queries

    public async Task<IActionResult> Queries([FromQuery] QueryFilter filter)
    {
        var model = new AdminQueriesViewModel
        {
            Filter = filter,
            Departments = await _db.DepartmentOptionsAsync(filter.DepartmentId),
            Queries = await PagedResult<QueryListItem>.CreateAsync(
                _db.Queries.AsNoTracking().ApplyFilter(filter).ToListItems(), filter.Page)
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(AssignViewModel model, string? returnUrl)
    {
        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == model.QueryId);
        if (query == null) return NotFound();

        var department = await _db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == model.DepartmentId);
        if (!ModelState.IsValid || department == null)
        {
            TempData["Error"] = "Choose a valid department.";
            return RedirectBack(returnUrl);
        }

        if (query.DepartmentId != department.Id)
        {
            query.DepartmentId = department.Id;
            query.AssignedStaffId = null;   // the previous staff member belongs to another department
        }
        if (query.Status == QueryStatus.Submitted) query.Status = QueryStatus.Assigned;
        query.UpdatedOn = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{query.Reference} is now assigned to {department.Name}.";
        return RedirectBack(returnUrl);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseQuery(int id, string? returnUrl)
    {
        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null) return NotFound();

        query.Status = QueryStatus.Closed;
        query.UpdatedOn = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{query.Reference} was closed.";
        return RedirectBack(returnUrl);
    }

    // ------------------------------------------------------------------ Users

    public async Task<IActionResult> Users(string? search, UserRole? role)
    {
        return View(await BuildUsersModelAsync(search, role, new UserFormViewModel(), showDrawer: false));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveUser(UserFormViewModel form)
    {
        var email = form.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var isNew = form.Id == 0;

        User? user = null;
        if (!isNew)
        {
            user = await _db.Users.FirstOrDefaultAsync(u => u.Id == form.Id);
            if (user == null) return NotFound();
        }

        // Rules that depend on the chosen role.
        if (isNew && string.IsNullOrWhiteSpace(form.Password))
        {
            ModelState.AddModelError(nameof(form.Password), "Set an initial password for the new user.");
        }
        if (form.Role == UserRole.Student && string.IsNullOrWhiteSpace(form.RegistrationNo))
        {
            ModelState.AddModelError(nameof(form.RegistrationNo), "Students need a registration number.");
        }
        if (form.Role == UserRole.Staff && form.DepartmentId == null)
        {
            ModelState.AddModelError(nameof(form.DepartmentId), "Staff members must belong to a department.");
        }
        if (form.DepartmentId != null && !await _db.Departments.AnyAsync(d => d.Id == form.DepartmentId))
        {
            ModelState.AddModelError(nameof(form.DepartmentId), "Choose a valid department.");
        }
        if (await _db.Users.AnyAsync(u => u.Email == email && u.Id != form.Id))
        {
            ModelState.AddModelError(nameof(form.Email), "Another account already uses this email.");
        }
        if (!string.IsNullOrWhiteSpace(form.RegistrationNo) &&
            await _db.Users.AnyAsync(u => u.RegistrationNo == form.RegistrationNo!.Trim() && u.Id != form.Id))
        {
            ModelState.AddModelError(nameof(form.RegistrationNo), "This registration number is already in use.");
        }
        if (!isNew && user!.Id == User.GetUserId() && form.Role != UserRole.Admin)
        {
            ModelState.AddModelError(nameof(form.Role), "You cannot remove your own administrator role.");
        }

        if (!ModelState.IsValid)
        {
            form.Password = null;
            return View("Users", await BuildUsersModelAsync(null, null, form, showDrawer: true));
        }

        user ??= new User();
        user.FullName = form.FullName.Trim();
        user.Email = email;
        user.Role = form.Role;
        user.RegistrationNo = form.Role == UserRole.Student ? form.RegistrationNo!.Trim().ToUpperInvariant() : null;
        user.DepartmentId = form.Role == UserRole.Staff ? form.DepartmentId : null;
        if (!string.IsNullOrWhiteSpace(form.Password))
        {
            user.PasswordHash = _auth.HashPassword(user, form.Password);
        }
        if (isNew) _db.Users.Add(user);

        await _db.SaveChangesAsync();
        TempData["Success"] = isNew ? $"{user.FullName} was added." : $"{user.FullName} was updated.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUser(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound();

        if (user.Id == User.GetUserId())
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Users));
        }

        user.IsActive = !user.IsActive;
        await _db.SaveChangesAsync();

        TempData["Success"] = user.IsActive
            ? $"{user.FullName} can sign in again."
            : $"{user.FullName} was deactivated and lost sign-in access.";
        return RedirectToAction(nameof(Users));
    }

    private async Task<UsersViewModel> BuildUsersModelAsync(string? search, UserRole? role, UserFormViewModel form, bool showDrawer)
    {
        var users = _db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            users = users.Where(u => u.FullName.Contains(term) || u.Email.Contains(term));
        }
        if (role != null) users = users.Where(u => u.Role == role);

        return new UsersViewModel
        {
            Search = search,
            RoleFilter = role,
            Form = form,
            ShowDrawer = showDrawer,
            CurrentUserId = User.GetUserId(),
            Departments = await _db.DepartmentOptionsAsync(),
            Users = await users.OrderBy(u => u.Role).ThenBy(u => u.FullName)
                .Select(u => new UserRow
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    Role = u.Role,
                    DepartmentId = u.DepartmentId,
                    DepartmentName = u.Department == null ? null : u.Department.Name,
                    RegistrationNo = u.RegistrationNo,
                    IsActive = u.IsActive
                }).ToListAsync()
        };
    }

    // ------------------------------------------------------------------ Departments & categories

    public async Task<IActionResult> Departments()
    {
        var openStatuses = new[] { QueryStatus.Submitted, QueryStatus.Assigned, QueryStatus.InProgress };

        var model = new CatalogViewModel
        {
            DepartmentOptions = await _db.DepartmentOptionsAsync(),
            Departments = await _db.Departments.AsNoTracking().OrderBy(d => d.Name)
                .Select(d => new DepartmentRow
                {
                    Id = d.Id,
                    Name = d.Name,
                    Code = d.Code,
                    Description = d.Description,
                    StaffCount = d.Staff.Count,
                    OpenQueries = d.Queries.Count(q => openStatuses.Contains(q.Status))
                }).ToListAsync(),
            Categories = await _db.QueryCategories.AsNoTracking().OrderBy(c => c.Name)
                .Select(c => new CategoryRow
                {
                    Id = c.Id,
                    Name = c.Name,
                    DefaultDepartmentId = c.DefaultDepartmentId,
                    DefaultDepartmentName = c.DefaultDepartment == null ? null : c.DefaultDepartment.Name,
                    ActiveQueries = c.Queries.Count(q => openStatuses.Contains(q.Status))
                }).ToListAsync()
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDepartment(DepartmentFormViewModel form)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstError();
            return RedirectToAction(nameof(Departments));
        }

        var name = form.Name.Trim();
        if (await _db.Departments.AnyAsync(d => d.Name == name && d.Id != form.Id))
        {
            TempData["Error"] = $"A department called \"{name}\" already exists.";
            return RedirectToAction(nameof(Departments));
        }

        var department = form.Id == 0 ? new Department() : await _db.Departments.FirstOrDefaultAsync(d => d.Id == form.Id);
        if (department == null) return NotFound();

        department.Name = name;
        department.Code = form.Code.Trim().ToUpperInvariant();
        department.Description = form.Description?.Trim();
        if (form.Id == 0) _db.Departments.Add(department);

        await _db.SaveChangesAsync();
        TempData["Success"] = form.Id == 0 ? $"Department {name} added." : $"Department {name} updated.";
        return RedirectToAction(nameof(Departments));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDepartment(int id)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id);
        if (department == null) return NotFound();

        var inUse = await _db.Queries.AnyAsync(q => q.DepartmentId == id)
                    || await _db.Users.AnyAsync(u => u.DepartmentId == id)
                    || await _db.QueryCategories.AnyAsync(c => c.DefaultDepartmentId == id);
        if (inUse)
        {
            TempData["Error"] = $"Cannot delete {department.Name} — it is currently in use by queries, staff or categories.";
            return RedirectToAction(nameof(Departments));
        }

        _db.Departments.Remove(department);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Department {department.Name} deleted.";
        return RedirectToAction(nameof(Departments));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(CategoryFormViewModel form)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstError();
            return RedirectToAction(nameof(Departments));
        }

        var name = form.Name.Trim();
        if (await _db.QueryCategories.AnyAsync(c => c.Name == name && c.Id != form.Id))
        {
            TempData["Error"] = $"A category called \"{name}\" already exists.";
            return RedirectToAction(nameof(Departments));
        }
        if (form.DefaultDepartmentId != null && !await _db.Departments.AnyAsync(d => d.Id == form.DefaultDepartmentId))
        {
            TempData["Error"] = "Choose a valid default department.";
            return RedirectToAction(nameof(Departments));
        }

        var category = form.Id == 0 ? new QueryCategory() : await _db.QueryCategories.FirstOrDefaultAsync(c => c.Id == form.Id);
        if (category == null) return NotFound();

        category.Name = name;
        category.DefaultDepartmentId = form.DefaultDepartmentId;
        if (form.Id == 0) _db.QueryCategories.Add(category);

        await _db.SaveChangesAsync();
        TempData["Success"] = form.Id == 0 ? $"Category {name} added." : $"Category {name} updated.";
        return RedirectToAction(nameof(Departments));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _db.QueryCategories.FirstOrDefaultAsync(c => c.Id == id);
        if (category == null) return NotFound();

        if (await _db.Queries.AnyAsync(q => q.CategoryId == id))
        {
            TempData["Error"] = $"Cannot delete {category.Name} — queries already use this category.";
            return RedirectToAction(nameof(Departments));
        }

        _db.QueryCategories.Remove(category);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Category {category.Name} deleted.";
        return RedirectToAction(nameof(Departments));
    }

    // ------------------------------------------------------------------ helpers

    private string FirstError() =>
        ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Please check the form and try again.";

    private IActionResult RedirectBack(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Queries));
}
