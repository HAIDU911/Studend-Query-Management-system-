using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SQMS.Api.Dtos;
using SQMS.Services;

namespace SQMS.Api;

[ApiController]
[IgnoreAntiforgeryToken]
[Route("api/auth")]
[Produces("application/json")]
public class AuthApiController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthApiController(AuthService auth)
    {
        _auth = auth;
    }

    /// <summary>
    /// Signs the user in with the same cookie the MVC site uses. Postman stores the cookie,
    /// so every following request is authorised.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var (result, user) = await _auth.ValidateAsync(request.Email, request.Password);
        if (result != LoginResult.Success || user == null)
        {
            // Same message for "unknown user", "wrong password" and "deactivated": no account probing.
            return Unauthorized(new { message = "Invalid email or password." });
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            AuthService.BuildPrincipal(user));

        return Ok(new LoginResponseDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.ToString(),
            Department = user.Department?.Name
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}
