using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SQMS.Data;
using SQMS.Models;

namespace SQMS.Services;

public enum LoginResult
{
    Success,
    InvalidCredentials,
    Deactivated
}

/// <summary>
/// One place that checks credentials and builds the cookie identity. Both the MVC
/// AccountController and the /api/auth/login endpoint use it, so they behave identically.
/// </summary>
public class AuthService
{
    private readonly ApplicationDbContext _db;
    private readonly IPasswordHasher<User> _hasher;

    public AuthService(ApplicationDbContext db, IPasswordHasher<User> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<(LoginResult Result, User? User)> ValidateAsync(string email, string password)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var user = await _db.Users.Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Email == normalized);

        if (user == null)
        {
            return (LoginResult.InvalidCredentials, null);
        }

        var check = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (check == PasswordVerificationResult.Failed)
        {
            return (LoginResult.InvalidCredentials, null);
        }

        // Only tell the person their account is deactivated after the password was right.
        return user.IsActive ? (LoginResult.Success, user) : (LoginResult.Deactivated, null);
    }

    public string HashPassword(User user, string password) => _hasher.HashPassword(user, password);

    public static ClaimsPrincipal BuildPrincipal(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        if (user.DepartmentId != null)
        {
            claims.Add(new Claim(SqmsClaims.DepartmentId, user.DepartmentId.Value.ToString()));
            if (user.Department != null)
            {
                claims.Add(new Claim(SqmsClaims.DepartmentName, user.Department.Name));
            }
        }

        if (!string.IsNullOrEmpty(user.RegistrationNo))
        {
            claims.Add(new Claim(SqmsClaims.RegistrationNo, user.RegistrationNo));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}
