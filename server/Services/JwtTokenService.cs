using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Dashop.Api.Data;
using Dashop.Api.Dtos;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Dashop.Api.Services;

public sealed class JwtTokenService(IOptionsMonitor<JwtBearerOptions> jwtOptions)
{
    public LoginResponse Create(AppUser user)
    {
        var settings = jwtOptions.Get(JwtBearerDefaults.AuthenticationScheme)
            .TokenValidationParameters;

        var signingKey = settings.IssuerSigningKey
            ?? throw new InvalidOperationException("The JWT signing key is missing.");

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(30);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email)
        };

        foreach (var role in user.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var token = new JwtSecurityToken(
            issuer: settings.ValidIssuer,
            audience: settings.ValidAudience,
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(
                signingKey, SecurityAlgorithms.HmacSha512));

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        return new LoginResponse(accessToken, expiresAt);
    }
}