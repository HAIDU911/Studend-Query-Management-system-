using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQMS.Data;
using SQMS.Models;
using SQMS.Services;
using SQMS.ViewModels;

namespace SQMS.Controllers;

[Authorize(Roles = nameof(UserRole.Student))]
public class StudentController : Controller
{
    private readonly ApplicationDbContext _db;

    public StudentController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Student  - "My Queries"
    public async Task<IActionResult> Index([FromQuery] QueryFilter filter)
    {
        var mine = _db.Queries.AsNoTracking().VisibleTo(User);

        var model = new StudentIndexViewModel
        {
            Filter = filter,
            Total = await mine.CountAsync(),
            Active = await mine.CountAsync(q => q.Status == QueryStatus.Submitted || q.Status == QueryStatus.Assigned || q.Status == QueryStatus.InProgress),
            Resolved = await mine.CountAsync(q => q.Status == QueryStatus.Resolved),
            Queries = await PagedResult<QueryListItem>.CreateAsync(mine.ApplyFilter(filter).ToListItems(), filter.Page)
        };
        return View(model);
    }

    // GET /Student/Create
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new QueryFormViewModel { Categories = await _db.CategoryOptionsAsync() };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QueryFormViewModel model)
    {
        var category = await _db.QueryCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == model.CategoryId);
        if (category == null && model.CategoryId > 0)
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Choose a valid category.");
        }

        if (!ModelState.IsValid)
        {
            model.Categories = await _db.CategoryOptionsAsync(model.CategoryId);
            return View(model);
        }

        var query = new StudentQuery
        {
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            Priority = model.Priority,
            Status = QueryStatus.Submitted,
            StudentId = User.GetUserId(),
            CategoryId = category!.Id,
            // The category decides which department receives the query.
            DepartmentId = category.DefaultDepartmentId
        };

        _db.Queries.Add(query);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Query {query.Reference} submitted. Your request has been logged and routed to the department queue.";
        return RedirectToAction(nameof(Details), new { id = query.Id });
    }

    // GET /Student/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var query = await QueryDetailsBuilder.FindAsync(_db, id);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();   // ownership check

        return View(await QueryDetailsBuilder.BuildAsync(_db, query, User));
    }

    // GET /Student/Edit/5  (only while Submitted)
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var query = await _db.Queries.AsNoTracking().FirstOrDefaultAsync(q => q.Id == id);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();
        if (!QueryRules.StudentCanEditOrDelete(query))
        {
            TempData["Error"] = "This query can no longer be edited because it has left the Submitted status.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new QueryFormViewModel
        {
            Id = query.Id,
            Reference = query.Reference,
            Title = query.Title,
            Description = query.Description,
            CategoryId = query.CategoryId,
            Priority = query.Priority,
            Categories = await _db.CategoryOptionsAsync(query.CategoryId)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, QueryFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();
        if (!QueryRules.StudentCanEditOrDelete(query))
        {
            TempData["Error"] = "This query can no longer be edited because it has left the Submitted status.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var category = await _db.QueryCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == model.CategoryId);
        if (category == null && model.CategoryId > 0)
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Choose a valid category.");
        }

        if (!ModelState.IsValid)
        {
            model.Reference = query.Reference;
            model.Categories = await _db.CategoryOptionsAsync(model.CategoryId);
            return View(model);
        }

        query.Title = model.Title.Trim();
        query.Description = model.Description.Trim();
        query.Priority = model.Priority;
        query.CategoryId = category!.Id;
        query.DepartmentId = category.DefaultDepartmentId;
        query.UpdatedOn = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Changes saved to {query.Reference}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();
        if (!QueryRules.StudentCanEditOrDelete(query))
        {
            TempData["Error"] = "Only queries in the Submitted status can be deleted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _db.Queries.Remove(query);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Query {query.Reference} was deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(ReplyViewModel model)
    {
        var query = await _db.Queries.Include(q => q.Responses).FirstOrDefaultAsync(q => q.Id == model.QueryId);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();

        if (!QueryRules.CanReply(query))
        {
            TempData["Error"] = "This query is closed, so replies are disabled.";
            return RedirectToAction(nameof(Details), new { id = query.Id });
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Write a message before sending.";
            return RedirectToAction(nameof(Details), new { id = query.Id });
        }

        // Students can never create internal notes, whatever the form says.
        QueryRules.AddResponse(query, User, model.Message, internalNote: false);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your reply was sent.";
        return RedirectToAction(nameof(Details), new { id = query.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reopen(int id)
    {
        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();

        if (!QueryRules.StudentCanReopen(query))
        {
            TempData["Error"] = "Only a Resolved query can be reopened, and only once.";
            return RedirectToAction(nameof(Details), new { id });
        }

        query.Status = QueryStatus.InProgress;
        query.ReopenCount++;
        query.UpdatedOn = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{query.Reference} was reopened and returned to the department.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id)
    {
        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();

        if (!QueryRules.StudentCanClose(query))
        {
            TempData["Error"] = "You can close a query once it has been resolved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        query.Status = QueryStatus.Closed;
        query.UpdatedOn = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{query.Reference} is now closed. Thank you for confirming.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
