using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SQMS.Models;
using SQMS.Services;
using SQMS.ViewModels;

namespace SQMS.Controllers;

public class HomeController : Controller
{
    /// <summary>Sends each role to its own landing page.</summary>
    [AllowAnonymous]
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("Login", "Account");
        }

        return User.GetRole() switch
        {
            UserRole.Student => RedirectToAction("Index", "Student"),
            UserRole.Staff => RedirectToAction("Index", "Staff"),
            _ => RedirectToAction("Dashboard", "Admin")
        };
    }

    [AllowAnonymous]
    public IActionResult HttpStatus(int code)
    {
        var model = code switch
        {
            403 => new ErrorViewModel
            {
                Code = 403,
                Title = "Access Denied",
                Message = "You do not have permission to view this page or perform this action. If you believe your role permissions need updating, contact the Office of the Registrar."
            },
            404 => new ErrorViewModel
            {
                Code = 404,
                Title = "Page Not Found",
                Message = "The page or query you are looking for does not exist, or it was removed. Check the address or return to your dashboard."
            },
            _ => new ErrorViewModel
            {
                Code = code,
                Title = "Unable to Complete Request",
                Message = "Something went wrong while processing your request."
            }
        };

        Response.StatusCode = code;
        return View("Error", model);
    }

    [AllowAnonymous, ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        Response.StatusCode = 500;
        return View(new ErrorViewModel
        {
            Code = 500,
            Title = "Unable to Complete Request",
            Message = "An unexpected error occurred on the SQMS server while processing your request. No data was lost. Please try again in a few moments, or contact IT Services if the issue persists.",
            IncidentId = $"INC-{DateTime.UtcNow:yyyy}-{Math.Abs(Activity.Current?.Id?.GetHashCode() ?? HttpContext.TraceIdentifier.GetHashCode()) % 10000:D4}"
        });
    }
}
