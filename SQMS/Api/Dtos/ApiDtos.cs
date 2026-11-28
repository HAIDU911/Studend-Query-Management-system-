using System.ComponentModel.DataAnnotations;
using SQMS.Models;

namespace SQMS.Api.Dtos;

// DTOs only: database entities (and password hashes) are never returned by the API.

public class LoginRequestDto
{
    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? Department { get; set; }
}

public class QueryListItemDto
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string Student { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; }
}

public class ResponseDto
{
    public int Id { get; set; }
    public string Responder { get; set; } = string.Empty;
    public string ResponderRole { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    /// <summary>Only ever true for staff/admin callers; students never receive internal notes.</summary>
    public bool IsInternalNote { get; set; }
    public DateTime CreatedOn { get; set; }
}

public class QueryDetailDto : QueryListItemDto
{
    public string Description { get; set; } = string.Empty;
    public string? AssignedStaff { get; set; }
    public int ReopenCount { get; set; }
    public List<ResponseDto> Responses { get; set; } = new();
}

public class CreateQueryDto
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "Title must be between 5 and 150 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(600, MinimumLength = 15, ErrorMessage = "Description must be between 15 and 600 characters.")]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "CategoryId must be a valid category id.")]
    public int CategoryId { get; set; }

    /// <summary>Low, Medium or High (defaults to Medium).</summary>
    public string? Priority { get; set; }
}

public class UpdateStatusDto
{
    /// <summary>One of: Submitted, Assigned, In Progress (or InProgress), Resolved, Closed.</summary>
    [Required(ErrorMessage = "Status is required.")]
    public string Status { get; set; } = string.Empty;
}

public class CreateResponseDto
{
    [Required(ErrorMessage = "Message is required.")]
    [StringLength(2000, MinimumLength = 2, ErrorMessage = "Message must be between 2 and 2000 characters.")]
    public string Message { get; set; } = string.Empty;

    /// <summary>Staff only. A student sending true is rejected with 400.</summary>
    public bool IsInternalNote { get; set; }
}

public class StatusCountDto
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}
