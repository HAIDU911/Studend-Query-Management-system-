using System.Security.Claims;
using SQMS.Models;

namespace SQMS.Services;

public static class SqmsClaims
{
    public const string DepartmentId = "sqms:department_id";
    public const string DepartmentName = "sqms:department_name";
    public const string RegistrationNo = "sqms:registration_no";
}

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static UserRole GetRole(this ClaimsPrincipal user) =>
        Enum.Parse<UserRole>(user.FindFirstValue(ClaimTypes.Role)!);

    public static int? GetDepartmentId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(SqmsClaims.DepartmentId), out var id) ? id : null;

    public static string GetFullName(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

    public static string? GetRegistrationNo(this ClaimsPrincipal user) =>
        user.FindFirstValue(SqmsClaims.RegistrationNo);

    public static string? GetDepartmentName(this ClaimsPrincipal user) =>
        user.FindFirstValue(SqmsClaims.DepartmentName);
}
