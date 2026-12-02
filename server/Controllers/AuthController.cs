using System.Security.Claims;
using Dashop.Api.Data;
using Dashop.Api.Dtos;
using Dashop.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Dashop.Api.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(
    JsonUserStore userStore,
    IPasswordHasher<AppUser> passwordHasher,
    JwtTokenService jwtTokenService) : ControllerBase
{
    internal const string LoginRateLimitPolicy = "login";
    internal const string SessionCookieName = "__Host-dashop-session";
    private const string BrowserSessionHeader = "X-Dashop-Session";

    internal static bool IsBrowserSessionRequest(HttpRequest request) =>
        request.Headers[BrowserSessionHeader] == "1";

    private static CookieOptions CreateSessionCookieOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/"
    };

    [AllowAnonymous]
    [EnableRateLimiting(LoginRateLimitPolicy)]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userStore.FindByEmailAsync(
            request.Email, cancellationToken);

        if (user is null)
        {
            return Unauthorized();
        }

        var result = passwordHasher.VerifyHashedPassword(
            user, user.PasswordHash, request.Password);

        if (result == PasswordVerificationResult.Failed)
        {
            return Unauthorized();
        }

        var session = jwtTokenService.Create(user);
        if (!IsBrowserSessionRequest(Request))
        {
            return Ok(session);
        }

        var cookie = CreateSessionCookieOptions();
        cookie.Expires = session.ExpiresAt;
        Response.Cookies.Append(SessionCookieName, session.AccessToken, cookie);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        if (!IsBrowserSessionRequest(Request))
        {
            return BadRequest();
        }

        Response.Cookies.Delete(SessionCookieName, CreateSessionCookieOptions());
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<CurrentUserResponse> Me()
    {
        var subject = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!Guid.TryParse(subject, out var userId))
        {
            return Unauthorized();
        }

        var roles = User.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .ToArray();

        var email = User.FindFirst(ClaimTypes.Email)?.Value;

        return Ok(new CurrentUserResponse(userId, email, roles));
    }
}
