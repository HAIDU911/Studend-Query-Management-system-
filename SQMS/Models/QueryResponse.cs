using System.ComponentModel.DataAnnotations;

namespace SQMS.Models;

public class QueryResponse
{
    public int Id { get; set; }

    public int QueryId { get; set; }
    public StudentQuery? Query { get; set; }

    public int ResponderId { get; set; }
    public User? Responder { get; set; }

    [Required, StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    /// <summary>Internal notes are written by staff and never shown to the student.</summary>
    public bool IsInternalNote { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
