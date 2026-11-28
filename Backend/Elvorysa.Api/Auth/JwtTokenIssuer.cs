using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Elvorysa.Application.Auth;
using Elvorysa.Domain.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Elvorysa.Api.Auth;

public sealed class JwtTokenIssuer(IOptions<JwtSettings> options) : IAuthTokenIssuer
{
    private readonly JwtSettings _settings = options.Value;
    public int RefreshTokenDays => _settings.RefreshTokenDays;
    public IssuedAccessToken Issue(User user, Guid sessionId, DateTimeOffset now, DateTimeOffset sessionExpiresAt)
    {
        var expires = now.AddMinutes(_settings.AccessTokenMinutes);
        if (sessionExpiresAt < expires) expires = sessionExpiresAt;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("sid", sessionId.ToString()),
            new("role", user.Role.ToString()),
            new("email_verified", user.EmailVerified ? "true" : "false", ClaimValueTypes.Boolean),
            new(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        };
        var key = new SymmetricSecurityKey(Convert.FromBase64String(_settings.SigningKey));
        var token = new JwtSecurityToken(_settings.Issuer, _settings.Audience, claims,
            notBefore: now.UtcDateTime, expires: expires.UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
