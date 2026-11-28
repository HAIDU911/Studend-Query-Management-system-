using System.ComponentModel.DataAnnotations;

namespace SQMS.Models;

public class User
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Salted PBKDF2 hash produced by ASP.NET Core's PasswordHasher. Never a plain password.</summary>
    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    /// <summary>Only used by students, e.g. 2023-CS-114.</summary>
    [StringLength(30)]
    public string? RegistrationNo { get; set; }

    /// <summary>Only used by staff members: the department whose queries they answer.</summary>
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
