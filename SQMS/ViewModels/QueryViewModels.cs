using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SQMS.Models;
using SQMS.Services;

namespace SQMS.ViewModels;

/// <summary>Create / edit form for a student query.</summary>
public class QueryFormViewModel
{
    public int Id { get; set; }
    public string? Reference { get; set; }

    [Required(ErrorMessage = "Enter a concise subject line for your query.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "Title must be between 5 and 150 characters.")]
    [Display(Name = "Query Title")]
    public string Title { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Choose the category that matches your request.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Display(Name = "Priority")]
    public QueryPriority Priority { get; set; } = QueryPriority.Medium;

    [Required(ErrorMessage = "Describe your issue in at least 15 characters.")]
    [StringLength(600, MinimumLength = 15, ErrorMessage = "Description must be between 15 and 600 characters.")]
    public string Description { get; set; } = string.Empty;

    public List<SelectListItem> Categories { get; set; } = new();
}

public class ReplyViewModel
{
    public int QueryId { get; set; }

    [Required(ErrorMessage = "Write a message before sending.")]
    [StringLength(2000, MinimumLength = 2, ErrorMessage = "Message must be between 2 and 2000 characters.")]
    public string Message { get; set; } = string.Empty;

    /// <summary>Honoured for staff only; students can never create internal notes.</summary>
    public bool IsInternalNote { get; set; }
}

public class QueryListItem
{
    public int Id { get; set; }
    public DateTime CreatedOn { get; set; }
    public string Reference => UiHelpers.Reference(Id, CreatedOn);
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string? StudentRegNo { get; set; }
    public QueryPriority Priority { get; set; }
    public QueryStatus Status { get; set; }
}

/// <summary>The shared filter bar state (search / status / priority / department).</summary>
public class QueryFilter
{
    public string? Search { get; set; }
    public QueryStatus? Status { get; set; }
    public QueryPriority? Priority { get; set; }
    public int? DepartmentId { get; set; }
    public int Page { get; set; } = 1;

    public bool IsActive => !string.IsNullOrWhiteSpace(Search) || Status != null || Priority != null || DepartmentId != null;
}

public class MessageViewModel
{
    public string SenderName { get; set; } = string.Empty;
    public string RoleLabel { get; set; } = string.Empty;
    public UserRole SenderRole { get; set; }
    public bool IsInternalNote { get; set; }
    public DateTime CreatedOn { get; set; }
    public string Text { get; set; } = string.Empty;
}

/// <summary>Everything the student and staff detail pages need.</summary>
public class QueryDetailsViewModel
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string? StudentRegNo { get; set; }
    public string? AssignedStaffName { get; set; }
    public QueryStatus Status { get; set; }
    public QueryPriority Priority { get; set; }
    public DateTime CreatedOn { get; set; }
    public int ReopenCount { get; set; }
    public List<MessageViewModel> Messages { get; set; } = new();

    public ReplyViewModel Reply { get; set; } = new();

    // What the current user may do (decided in the controller via QueryRules).
    public bool CanReply { get; set; }
    public bool CanEdit { get; set; }
    public bool CanReopen { get; set; }
    public bool CanClose { get; set; }
    public List<SelectListItem> StatusOptions { get; set; } = new();
}

public class StatusUpdateViewModel
{
    public int QueryId { get; set; }

    [Required(ErrorMessage = "Choose a status.")]
    public QueryStatus Status { get; set; }
}
