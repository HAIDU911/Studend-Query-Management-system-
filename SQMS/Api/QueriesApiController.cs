using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQMS.Api.Dtos;
using SQMS.Data;
using SQMS.Models;
using SQMS.Services;
using SQMS.ViewModels;

namespace SQMS.Api;

[ApiController]
[IgnoreAntiforgeryToken]
[Authorize]
[Route("api/queries")]
[Produces("application/json")]
public class QueriesApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public QueriesApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>All queries the caller may see (staff: own department, admin: everything).</summary>
    [HttpGet]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<ActionResult<List<QueryListItemDto>>> GetAll([FromQuery] string? status = null)
    {
        var queries = _db.Queries.AsNoTracking().VisibleTo(User);

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!UiHelpers.TryParseStatus(status, out var parsed))
            {
                return BadRequest(new { message = "Unknown status filter." });
            }
            queries = queries.Where(q => q.Status == parsed);
        }

        var rows = await queries.OrderByDescending(q => q.CreatedOn).ToListItems().ToListAsync();
        return Ok(rows.Select(ToListDto).ToList());
    }

    /// <summary>Extra endpoint (bonus): number of visible queries per status.</summary>
    [HttpGet("stats")]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<ActionResult<List<StatusCountDto>>> GetStats()
    {
        var counts = await _db.Queries.AsNoTracking().VisibleTo(User)
            .GroupBy(q => q.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        return Ok(Enum.GetValues<QueryStatus>().Select(s => new StatusCountDto
        {
            Status = s.Label(),
            Count = counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0
        }).ToList());
    }

    /// <summary>One query with its conversation. Students get their own queries only, without internal notes.</summary>
    [HttpGet("{id:int}", Name = "GetQueryById")]
    public async Task<ActionResult<QueryDetailDto>> GetById(int id)
    {
        var query = await QueryDetailsBuilder.FindAsync(_db, id);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();

        var showInternal = User.GetRole() != UserRole.Student;
        var responses = await _db.QueryResponses.AsNoTracking()
            .Include(r => r.Responder)
            .Where(r => r.QueryId == id && (showInternal || !r.IsInternalNote))
            .OrderBy(r => r.CreatedOn)
            .ToListAsync();

        var dto = new QueryDetailDto
        {
            Description = query.Description,
            AssignedStaff = query.AssignedStaff?.FullName,
            ReopenCount = query.ReopenCount,
            Responses = responses.Select(ToResponseDto).ToList()
        };
        FillListFields(dto, query);
        return Ok(dto);
    }

    /// <summary>A student submits a new query.</summary>
    [HttpPost]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<QueryDetailDto>> Create([FromBody] CreateQueryDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var priority = QueryPriority.Medium;
        if (!string.IsNullOrWhiteSpace(request.Priority))
        {
            if (!Enum.TryParse(request.Priority.Trim(), ignoreCase: true, out priority) || !Enum.IsDefined(priority))
            {
                return BadRequest(new { message = "Priority must be Low, Medium or High." });
            }
        }

        var category = await _db.QueryCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CategoryId);
        if (category == null)
        {
            return BadRequest(new { message = "CategoryId does not match an existing category." });
        }

        var query = new StudentQuery
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = priority,
            Status = QueryStatus.Submitted,
            StudentId = User.GetUserId(),
            CategoryId = category.Id,
            DepartmentId = category.DefaultDepartmentId
        };
        _db.Queries.Add(query);
        await _db.SaveChangesAsync();

        var created = await QueryDetailsBuilder.FindAsync(_db, query.Id);
        var dto = new QueryDetailDto { Description = created!.Description };
        FillListFields(dto, created);

        return CreatedAtAction(nameof(GetById), new { id = query.Id }, dto);
    }

    /// <summary>Staff or admin changes the status. Returns 204 on success.</summary>
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Staff,Admin")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        // Only the five real statuses are accepted.
        if (!UiHelpers.TryParseStatus(request.Status, out var newStatus))
        {
            return BadRequest(new { message = "Status must be one of: Submitted, Assigned, In Progress, Resolved, Closed." });
        }

        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();   // staff: own department only

        if (!QueryRules.TryChangeStatus(query, newStatus, User))
        {
            return Forbid();   // e.g. staff trying to close a query
        }

        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>The owning student or a staff member of the query's department adds a reply.</summary>
    [HttpPost("{id:int}/responses")]
    [Authorize(Roles = "Student,Staff")]
    public async Task<ActionResult<ResponseDto>> AddResponse(int id, [FromBody] CreateResponseDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var query = await _db.Queries.Include(q => q.Responses).FirstOrDefaultAsync(q => q.Id == id);
        if (query == null) return NotFound();
        if (!QueryRules.CanView(query, User)) return Forbid();   // student: owner only, staff: own department

        if (User.GetRole() == UserRole.Student && request.IsInternalNote)
        {
            return BadRequest(new { message = "Students cannot create internal notes." });
        }
        if (!QueryRules.CanReply(query))
        {
            return BadRequest(new { message = "This query is closed and no longer accepts replies." });
        }

        var response = QueryRules.AddResponse(query, User, request.Message, request.IsInternalNote);
        await _db.SaveChangesAsync();

        var dto = new ResponseDto
        {
            Id = response.Id,
            Responder = User.GetFullName(),
            ResponderRole = User.GetRole().ToString(),
            Message = response.Message,
            IsInternalNote = response.IsInternalNote,
            CreatedOn = response.CreatedOn
        };
        return CreatedAtAction(nameof(GetById), new { id }, dto);
    }

    /// <summary>Administrators delete a query (its conversation is removed with it).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null) return NotFound();

        _db.Queries.Remove(query);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ---------------------------------------------------------------- mapping helpers

    private static QueryListItemDto ToListDto(QueryListItem row) => new()
    {
        Id = row.Id,
        Reference = row.Reference,
        Title = row.Title,
        Status = row.Status.Label(),
        Priority = row.Priority.ToString(),
        Category = row.CategoryName,
        Department = row.DepartmentName,
        Student = row.StudentName,
        CreatedOn = row.CreatedOn
    };

    private static void FillListFields(QueryListItemDto dto, StudentQuery query)
    {
        dto.Id = query.Id;
        dto.Reference = query.Reference;
        dto.Title = query.Title;
        dto.Status = query.Status.Label();
        dto.Priority = query.Priority.ToString();
        dto.Category = query.Category?.Name ?? string.Empty;
        dto.Department = query.Department?.Name;
        dto.Student = query.Student?.FullName ?? string.Empty;
        dto.CreatedOn = query.CreatedOn;
    }

    private static ResponseDto ToResponseDto(QueryResponse r) => new()
    {
        Id = r.Id,
        Responder = r.Responder?.FullName ?? string.Empty,
        ResponderRole = r.Responder?.Role.ToString() ?? string.Empty,
        Message = r.Message,
        IsInternalNote = r.IsInternalNote,
        CreatedOn = r.CreatedOn
    };
}
