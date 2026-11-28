using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SQMS.Models;

/// <summary>
/// One student request. Mapped to the "Queries" table; the class is called StudentQuery
/// so it never clashes with HttpRequest.Query or LINQ's query terminology.
/// </summary>
public class StudentQuery
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(600)]
    public string Description { get; set; } = string.Empty;

    public QueryStatus Status { get; set; } = QueryStatus.Submitted;
    public QueryPriority Priority { get; set; } = QueryPriority.Medium;

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedOn { get; set; } = DateTime.UtcNow;

    public int StudentId { get; set; }
    public User? Student { get; set; }

    public int CategoryId { get; set; }
    public QueryCategory? Category { get; set; }

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public int? AssignedStaffId { get; set; }
    public User? AssignedStaff { get; set; }

    /// <summary>A student may reopen a Resolved query only once.</summary>
    public int ReopenCount { get; set; }

    public List<QueryResponse> Responses { get; set; } = new();

    /// <summary>Human friendly reference such as Q-2026-0142 (not stored).</summary>
    [NotMapped]
    public string Reference => Services.UiHelpers.Reference(Id, CreatedOn);
}
