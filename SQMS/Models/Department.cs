using System.ComponentModel.DataAnnotations;

namespace SQMS.Models;

public class Department
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Short code shown in the admin table, e.g. FIN.</summary>
    [Required, StringLength(10)]
    public string Code { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public List<User> Staff { get; set; } = new();
    public List<QueryCategory> Categories { get; set; } = new();
    public List<StudentQuery> Queries { get; set; } = new();
}
