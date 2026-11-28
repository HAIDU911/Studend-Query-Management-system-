using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SQMS.Models;

namespace SQMS.ViewModels;

public class UserFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the person's full name.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Full name must be between 3 and 100 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter an email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(150)]
    [Display(Name = "University Email")]
    public string Email { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Staff;

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [StringLength(30)]
    [Display(Name = "Registration Number")]
    public string? RegistrationNo { get; set; }

    /// <summary>Required for new users; leave blank when editing to keep the current password.</summary>
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }
}

public class UserRow
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string? DepartmentName { get; set; }
    public int? DepartmentId { get; set; }
    public string? RegistrationNo { get; set; }
    public bool IsActive { get; set; }
}

public class UsersViewModel
{
    public List<UserRow> Users { get; set; } = new();
    public string? Search { get; set; }
    public UserRole? RoleFilter { get; set; }
    public UserFormViewModel Form { get; set; } = new();
    public bool ShowDrawer { get; set; }
    public List<SelectListItem> Departments { get; set; } = new();
    public int CurrentUserId { get; set; }
}

public class DepartmentRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int OpenQueries { get; set; }
    public int StaffCount { get; set; }
}

public class CategoryRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? DefaultDepartmentId { get; set; }
    public string? DefaultDepartmentName { get; set; }
    public int ActiveQueries { get; set; }
}

public class DepartmentFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the department name.")]
    [StringLength(100, ErrorMessage = "Name can be at most 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a short code.")]
    [StringLength(10, ErrorMessage = "Code can be at most 10 characters.")]
    public string Code { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the category name.")]
    [StringLength(100, ErrorMessage = "Name can be at most 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Default department")]
    public int? DefaultDepartmentId { get; set; }
}

public class CatalogViewModel
{
    public List<DepartmentRow> Departments { get; set; } = new();
    public List<CategoryRow> Categories { get; set; } = new();
    public List<SelectListItem> DepartmentOptions { get; set; } = new();
}

public class AssignViewModel
{
    public int QueryId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a department.")]
    public int DepartmentId { get; set; }
}

public class ErrorViewModel
{
    public int Code { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? IncidentId { get; set; }
}
