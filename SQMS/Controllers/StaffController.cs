using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQMS.Data;
using SQMS.Models;
using SQMS.Services;
using SQMS.ViewModels;

namespace SQMS.Controllers;

[Authorize(Roles = nameof(UserRole.Staff))]
public class StaffController : Controller
{
    private readonly ApplicationDbContext _db;

    public StaffController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Staff - staff home with the open-query count
    public async Task<IActionResult> Index()
    {
        var me = User.GetUserId();
        var dept = _db.Queries.AsNoTracking().VisibleTo(User);
        var since = DateTime.UtcNow.AddHours(-24);
        var startOfToday = DateTime.UtcNow.Date;

        var open = dept.Where(q => q.Status == QueryStatus.Submitted || q.Status == QueryStatus.Assigned || q.Status == QueryStatus.InProgress);

        var model = new StaffHomeViewModel
        {
            StaffName = User.GetFullName(),
            DepartmentName = User.GetDepartmentName() ?? "Your department",
            OpenInDepartment = await open.CountAsync(),
            OpenHighPriority = await open.CountAsync(q => q.Priority == QueryPriority.High),
            NewLast24Hours = await dept.CountAsync(q => q.CreatedOn >= since),
            AssignedToMe = await open.CountAsync(q => q.AssignedStaffId == me),
            AwaitingMyAction = await open.CountAsync(q => q.AssignedStaffId == me && q.Status != QueryStatus.Resolved),
            ResolvedTodayByMe = await dept.CountAsync(q => q.AssignedStaffId == me && q.Status == QueryStatus.Resolved && q.UpdatedOn >= startOfToday),
            MedianFirstResponse = await MedianFirstResponseAsync(),
            // High priority first, then oldest first: that is the triage order.
            Recent = await open.OrderByDescending(q => q.Priority).ThenBy(q => q.CreatedOn).Take(3).ToListItems().ToListAsync()
        };
        return View(model);
    }

    // GET /Staff/Queue
    public async Task<IActionResult> Queue([FromQuery] QueryFilter filter)
    {
        var dept = _db.Queries.AsNoTracking().VisibleTo(User);
        var model = new StaffQueueViewModel
        {
            DepartmentName = User.GetDepartmentName() ?? "Department",
            Filter = filter,
            HighPriorityActive = await dept.CountAsync(q => q.Priority == QueryPriority.High &&
                (q.Status == QueryStatus.Submitted || q.Status == QueryStatus.Assigned || q.Status == QueryStatus.InProgress)),
            Queries = await PagedResult<QueryListItem>.CreateAsync(dept.ApplyFilter(filter).ToListItems(), filter.Page)
        };
        return View(model);
    }

    // GET /Staff/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var query = await QueryDetailsBuilder.FindAsync(_db, id);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();   // staff only work on their own department

        return View(await QueryDetailsBuilder.BuildAsync(_db, query, User));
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

        QueryRules.AddResponse(query, User, model.Message, model.IsInternalNote);
        await _db.SaveChangesAsync();

        TempData["Success"] = model.IsInternalNote ? "Internal note saved. The student cannot see it." : "Reply sent to the student.";
        return RedirectToAction(nameof(Details), new { id = query.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(StatusUpdateViewModel model)
    {
        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == model.QueryId);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();

        if (!ModelState.IsValid || !Enum.IsDefined(model.Status))
        {
            TempData["Error"] = "Choose one of the five valid statuses.";
            return RedirectToAction(nameof(Details), new { id = query.Id });
        }

        if (!QueryRules.TryChangeStatus(query, model.Status, User))
        {
            TempData["Error"] = $"Staff cannot set a query to {model.Status.Label()}. Only the student or an administrator closes a query.";
            return RedirectToAction(nameof(Details), new { id = query.Id });
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Status updated to {model.Status.Label()}.";
        return RedirectToAction(nameof(Details), new { id = query.Id });
    }

    /// <summary>Median time between a query arriving and the first visible staff reply.</summary>
    private async Task<string> MedianFirstResponseAsync()
    {
        var deptId = User.GetDepartmentId();
        var firstReplies = await _db.QueryResponses.AsNoTracking()
            .Where(r => r.Query!.DepartmentId == deptId && !r.IsInternalNote && r.Responder!.Role == UserRole.Staff)
            .GroupBy(r => new { r.QueryId, r.Query!.CreatedOn })
            .Select(g => new { g.Key.CreatedOn, First = g.Min(r => r.CreatedOn) })
            .ToListAsync();

        if (firstReplies.Count == 0) return "—";

        var minutes = firstReplies.Select(x => (x.First - x.CreatedOn).TotalMinutes).OrderBy(m => m).ToList();
        var mid = minutes.Count / 2;
        var median = minutes.Count % 2 == 1 ? minutes[mid] : (minutes[mid - 1] + minutes[mid]) / 2;

        var span = TimeSpan.FromMinutes(Math.Max(0, median));
        return span.TotalHours >= 1 ? $"{(int)span.TotalHours}h {span.Minutes}m" : $"{(int)span.TotalMinutes}m";
    }
}
