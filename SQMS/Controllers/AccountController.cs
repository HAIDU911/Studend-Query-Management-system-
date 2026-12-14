using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQMS.Data;
using SQMS.Models;
using SQMS.Services;
using SQMS.ViewModels;

namespace SQMS.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly AuthService _auth;

    public AccountController(ApplicationDbContext db, AuthService auth)
    {
        _db = db;
        _auth = auth;
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (result, user) = await _auth.ValidateAsync(model.Email, model.Password);

        if (result == LoginResult.Deactivated)
        {
            model.Deactivated = true;
            model.Password = string.Empty;
            return View(model);
        }

        if (result != LoginResult.Success || user == null)
        {
            ModelState.AddModelError(string.Empty, "The email address or password is incorrect.");
            model.Password = string.Empty;
            return View(model);
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            AuthService.BuildPrincipal(user),
            new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(model.RememberMe ? 24 * 14 : 8)
            });

        // Only follow local return URLs (prevents open-redirect attacks).
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        return View(new RegisterViewModel());
    }

    /// <summary>Self-registration creates students only. Staff and admins are added by an administrator.</summary>
    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        // Empty form fields bind as null, so trim defensively before validation runs.
        var email = (model.Email ?? string.Empty).Trim().ToLowerInvariant();
        var regNo = (model.RegistrationNo ?? string.Empty).Trim().ToUpperInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
        }
        if (await _db.Users.AnyAsync(u => u.RegistrationNo == regNo))
        {
            ModelState.AddModelError(nameof(model.RegistrationNo), "This registration number is already registered.");
        }

        if (!ModelState.IsValid)
        {
            model.Password = model.ConfirmPassword = string.Empty;
            return View(model);
        }

        var student = new User
        {
            FullName = model.FullName.Trim(),
            Email = email,
            RegistrationNo = regNo,
            Role = UserRole.Student,
            IsActive = true
        };
        student.PasswordHash = _auth.HashPassword(student, model.Password);

        _db.Users.Add(student);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Account created. Your student profile is ready — sign in to submit queries.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View("Error", new ErrorViewModel
    {
        Code = 403,
        Title = "Access Denied",
        Message = "You do not have permission to view this page or perform this action. If you believe your role permissions need updating, contact the Office of the Registrar."
    });
}
