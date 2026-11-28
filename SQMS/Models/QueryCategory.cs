using System.ComponentModel.DataAnnotations;

namespace SQMS.Models;

public class QueryCategory
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>New queries in this category are routed to this department automatically.</summary>
    public int? DefaultDepartmentId { get; set; }
    public Department? DefaultDepartment { get; set; }

    public List<StudentQuery> Queries { get; set; } = new();
}
