using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SQMS.Data;
using SQMS.Models;
using SQMS.ViewModels;

namespace SQMS.Services;

public static class QueryExtensions
{
    public static IQueryable<QueryListItem> ToListItems(this IQueryable<StudentQuery> queries) =>
        queries.Select(q => new QueryListItem
        {
            Id = q.Id,
            CreatedOn = q.CreatedOn,
            Title = q.Title,
            CategoryName = q.Category!.Name,
            DepartmentName = q.Department == null ? null : q.Department.Name,
            StudentName = q.Student!.FullName,
            StudentRegNo = q.Student.RegistrationNo,
            Priority = q.Priority,
            Status = q.Status
        });

    /// <summary>Applies the filter bar (search, status, priority, department) and newest-first order.</summary>
    public static IQueryable<StudentQuery> ApplyFilter(this IQueryable<StudentQuery> queries, QueryFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            int? idFromReference = ParseReferenceId(term);
            queries = queries.Where(q =>
                q.Title.Contains(term) ||
                q.Student!.FullName.Contains(term) ||
                (idFromReference != null && q.Id == idFromReference));
        }
        if (filter.Status != null) queries = queries.Where(q => q.Status == filter.Status);
        if (filter.Priority != null) queries = queries.Where(q => q.Priority == filter.Priority);
        if (filter.DepartmentId != null) queries = queries.Where(q => q.DepartmentId == filter.DepartmentId);

        return queries.OrderByDescending(q => q.CreatedOn);
    }

    /// <summary>"Q-2026-0142" (or just "142") becomes 142.</summary>
    private static int? ParseReferenceId(string term)
    {
        var digits = term.StartsWith("Q-", StringComparison.OrdinalIgnoreCase) ? term.Split('-').Last() : term;
        return int.TryParse(digits, out var id) ? id : null;
    }

    public static async Task<List<SelectListItem>> DepartmentOptionsAsync(this ApplicationDbContext db, int? selected = null) =>
        await db.Departments.AsNoTracking().OrderBy(d => d.Name)
            .Select(d => new SelectListItem { Value = d.Id.ToString(), Text = d.Name, Selected = d.Id == selected })
            .ToListAsync();

    public static async Task<List<SelectListItem>> CategoryOptionsAsync(this ApplicationDbContext db, int? selected = null)
    {
        var rows = await db.QueryCategories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name, Department = c.DefaultDepartment == null ? null : c.DefaultDepartment.Name })
            .ToListAsync();
        return rows.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = c.Department == null ? c.Name : $"{c.Name} ({c.Department})",
            Selected = c.Id == selected
        }).ToList();
    }
}

/// <summary>Builds the detail page model shared by the student and staff screens.</summary>
public static class QueryDetailsBuilder
{
    public static async Task<StudentQuery?> FindAsync(ApplicationDbContext db, int id) =>
        await db.Queries.AsNoTracking()
            .Include(q => q.Category)
            .Include(q => q.Department)
            .Include(q => q.Student)
            .Include(q => q.AssignedStaff)
            .FirstOrDefaultAsync(q => q.Id == id);

    public static async Task<QueryDetailsViewModel> BuildAsync(ApplicationDbContext db, StudentQuery query, ClaimsPrincipal user)
    {
        var role = user.GetRole();
        var showInternal = role != UserRole.Student;

        var responses = await db.QueryResponses.AsNoTracking()
            .Include(r => r.Responder)
            .Where(r => r.QueryId == query.Id && (showInternal || !r.IsInternalNote))
            .OrderBy(r => r.CreatedOn)
            .ToListAsync();

        var vm = new QueryDetailsViewModel
        {
            Id = query.Id,
            Reference = query.Reference,
            Title = query.Title,
            Description = query.Description,
            CategoryName = query.Category?.Name ?? "",
            DepartmentName = query.Department?.Name,
            StudentName = query.Student?.FullName ?? "",
            StudentRegNo = query.Student?.RegistrationNo,
            AssignedStaffName = query.AssignedStaff?.FullName,
            Status = query.Status,
            Priority = query.Priority,
            CreatedOn = query.CreatedOn,
            ReopenCount = query.ReopenCount,
            CanReply = QueryRules.CanReply(query),
            Reply = new ReplyViewModel { QueryId = query.Id }
        };

        // The student's original description is the first message in the conversation.
        vm.Messages.Add(new MessageViewModel
        {
            SenderName = vm.StudentName,
            RoleLabel = "Student",
            SenderRole = UserRole.Student,
            CreatedOn = query.CreatedOn,
            Text = query.Description
        });

        foreach (var r in responses)
        {
            vm.Messages.Add(new MessageViewModel
            {
                SenderName = r.Responder?.FullName ?? "",
                SenderRole = r.Responder?.Role ?? UserRole.Staff,
                RoleLabel = RoleLabel(r.Responder, query.Department?.Name),
                IsInternalNote = r.IsInternalNote,
                CreatedOn = r.CreatedOn,
                Text = r.Message
            });
        }

        if (role == UserRole.Student)
        {
            vm.CanEdit = QueryRules.StudentCanEditOrDelete(query);
            vm.CanReopen = QueryRules.StudentCanReopen(query);
            vm.CanClose = QueryRules.StudentCanClose(query);
        }
        else
        {
            vm.StatusOptions = QueryRules.AllowedStatuses(role)
                .Select(s => new SelectListItem { Value = s.ToString(), Text = s.Label(), Selected = s == query.Status })
                .ToList();
        }

        return vm;
    }

    private static string RoleLabel(User? user, string? departmentName) => user?.Role switch
    {
        UserRole.Student => "Student",
        UserRole.Admin => "Administrator",
        UserRole.Staff => string.IsNullOrEmpty(departmentName) ? "Staff" : $"{departmentName} Staff",
        _ => ""
    };
}
