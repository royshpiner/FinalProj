using Dashop.Api.Data;
using Dashop.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Dashop.Api.Services;
using System.Security.Claims;

namespace Dashop.Api.Controllers;


[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    JsonUserStore userStore,
    IPasswordHasher<AppUser> passwordHasher,
    JwtTokenService jwtTokenService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(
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

        return Ok(jwtTokenService.Create(user));
    }
    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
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

        return Ok(new { userId, email, roles });
    }
}