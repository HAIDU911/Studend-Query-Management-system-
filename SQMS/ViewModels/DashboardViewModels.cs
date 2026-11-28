using Microsoft.AspNetCore.Mvc.Rendering;
using SQMS.Models;
using SQMS.Services;

namespace SQMS.ViewModels;

public class StudentIndexViewModel
{
    public PagedResult<QueryListItem> Queries { get; set; } = new();
    public QueryFilter Filter { get; set; } = new();
    public int Total { get; set; }
    public int Active { get; set; }
    public int Resolved { get; set; }
}

public class StaffHomeViewModel
{
    public string StaffName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int OpenInDepartment { get; set; }
    public int OpenHighPriority { get; set; }
    public int NewLast24Hours { get; set; }
    public int AssignedToMe { get; set; }
    public int ResolvedTodayByMe { get; set; }
    public int AwaitingMyAction { get; set; }
    public string MedianFirstResponse { get; set; } = "—";
    public List<QueryListItem> Recent { get; set; } = new();
}

public class StaffQueueViewModel
{
    public string DepartmentName { get; set; } = string.Empty;
    public int HighPriorityActive { get; set; }
    public PagedResult<QueryListItem> Queries { get; set; } = new();
    public QueryFilter Filter { get; set; } = new();
}

public class CountRow
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public QueryStatus? Status { get; set; }
}

public class ActivityRow
{
    public int QueryId { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Event { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Actor { get; set; } = string.Empty;
    public DateTime When { get; set; }
}

public class AdminDashboardViewModel
{
    public int Total { get; set; }
    public int NewThisWeek { get; set; }
    public List<CountRow> ByStatus { get; set; } = new();
    public List<CountRow> ByDepartment { get; set; } = new();
    public List<ActivityRow> Recent { get; set; } = new();
}

public class AdminQueriesViewModel
{
    public PagedResult<QueryListItem> Queries { get; set; } = new();
    public QueryFilter Filter { get; set; } = new();
    public List<SelectListItem> Departments { get; set; } = new();
}
