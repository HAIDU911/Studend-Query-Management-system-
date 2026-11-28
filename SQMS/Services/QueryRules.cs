using System.Security.Claims;
using SQMS.Models;

namespace SQMS.Services;

/// <summary>
/// Every business rule about who may see or change a query lives here, so the MVC
/// controllers and the Web API always apply exactly the same checks.
/// </summary>
public static class QueryRules
{
    /// <summary>Limits a query list to what the signed-in user is allowed to see.</summary>
    public static IQueryable<StudentQuery> VisibleTo(this IQueryable<StudentQuery> queries, ClaimsPrincipal user)
    {
        switch (user.GetRole())
        {
            case UserRole.Student:
                var studentId = user.GetUserId();
                return queries.Where(q => q.StudentId == studentId);
            case UserRole.Staff:
                var departmentId = user.GetDepartmentId();
                return queries.Where(q => q.DepartmentId == departmentId);
            default:
                return queries;
        }
    }

    /// <summary>Ownership check used for single-query access (prevents changing the id in the URL).</summary>
    public static bool CanView(StudentQuery query, ClaimsPrincipal user) => user.GetRole() switch
    {
        UserRole.Student => query.StudentId == user.GetUserId(),
        UserRole.Staff => query.DepartmentId != null && query.DepartmentId == user.GetDepartmentId(),
        UserRole.Admin => true,
        _ => false
    };

    public static bool IsOpen(QueryStatus status) =>
        status is QueryStatus.Submitted or QueryStatus.Assigned or QueryStatus.InProgress;

    public static bool StudentCanEditOrDelete(StudentQuery q) => q.Status == QueryStatus.Submitted;
    public static bool CanReply(StudentQuery q) => q.Status != QueryStatus.Closed;
    public static bool StudentCanReopen(StudentQuery q) => q.Status == QueryStatus.Resolved && q.ReopenCount < 1;
    public static bool StudentCanClose(StudentQuery q) => q.Status == QueryStatus.Resolved;

    /// <summary>Statuses a role may choose. Only the student or an administrator closes a query.</summary>
    public static QueryStatus[] AllowedStatuses(UserRole role) => role switch
    {
        UserRole.Admin => Enum.GetValues<QueryStatus>(),
        UserRole.Staff => new[] { QueryStatus.Assigned, QueryStatus.InProgress, QueryStatus.Resolved },
        _ => Array.Empty<QueryStatus>()
    };

    /// <summary>Applies a status change and returns false when the role is not allowed to make it.</summary>
    public static bool TryChangeStatus(StudentQuery query, QueryStatus target, ClaimsPrincipal user)
    {
        if (!AllowedStatuses(user.GetRole()).Contains(target)) return false;
        query.Status = target;
        query.UpdatedOn = DateTime.UtcNow;
        if (user.GetRole() == UserRole.Staff && query.AssignedStaffId == null)
        {
            query.AssignedStaffId = user.GetUserId();
        }
        return true;
    }

    /// <summary>
    /// Adds a response and moves the query forward when a staff member answers it for the first time.
    /// </summary>
    public static QueryResponse AddResponse(StudentQuery query, ClaimsPrincipal user, string message, bool internalNote)
    {
        var role = user.GetRole();
        var response = new QueryResponse
        {
            QueryId = query.Id,
            ResponderId = user.GetUserId(),
            Message = message.Trim(),
            IsInternalNote = role == UserRole.Staff && internalNote,
            CreatedOn = DateTime.UtcNow
        };

        query.UpdatedOn = response.CreatedOn;

        if (role == UserRole.Staff)
        {
            query.AssignedStaffId ??= user.GetUserId();
            if (!response.IsInternalNote && query.Status is QueryStatus.Submitted or QueryStatus.Assigned)
            {
                query.Status = QueryStatus.InProgress;
            }
        }

        query.Responses.Add(response);
        return response;
    }
}
