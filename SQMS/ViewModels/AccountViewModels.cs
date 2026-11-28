using System.ComponentModel.DataAnnotations;

namespace SQMS.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Enter your university email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid university email address.")]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your password.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }

    /// <summary>Set by the controller when the account exists but was deactivated.</summary>
    public bool Deactivated { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Enter your full name as on your student ID.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Full name must be between 3 and 100 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your registration number.")]
    [RegularExpression(@"^\d{4}-[A-Za-z]{2,4}-\d{2,4}$", ErrorMessage = "Format: YYYY-DEPT-NNN (e.g., 2024-EE-042).")]
    [Display(Name = "Registration Number")]
    public string RegistrationNo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your university email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid university email address.")]
    [RegularExpression(@"^[^\s@]+@university\.edu\.pk$", ErrorMessage = "Email must end with @university.edu.pk.")]
    [StringLength(150)]
    [Display(Name = "University Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Create a password.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [RegularExpression(@"^(?=.*[A-Z])(?=.*\d).+$", ErrorMessage = "Password needs 1 uppercase letter and 1 number.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Re-enter your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
