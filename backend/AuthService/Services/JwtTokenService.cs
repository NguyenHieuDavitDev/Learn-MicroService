using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AuthService.Messaging;
using Microsoft.IdentityModel.Tokens;
using Shared.Auth;

namespace AuthService.Services;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) CreateAccessToken(ExternalUserDto user, Guid tokenId);
    string CreateRefreshToken();
    DateTime GetRefreshExpiry();
}

public class JwtTokenService : IJwtTokenService
{
    public const string PermissionClaimType = "permission";
    public const string PositionClaimType = "position";

    private readonly JwtSettings _settings;

    public JwtTokenService(IConfiguration configuration) =>
        _settings = JwtSettings.From(configuration);

    public (string Token, DateTime ExpiresAt) CreateAccessToken(ExternalUserDto user, Guid tokenId)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_settings.ExpiryMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, tokenId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.Username),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role),
        };

        foreach (var code in user.PermissionCodes ?? [])
        {
            if (!string.IsNullOrWhiteSpace(code))
                claims.Add(new Claim(PermissionClaimType, code.Trim()));
        }

        foreach (var position in user.Positions ?? [])
        {
            if (!string.IsNullOrWhiteSpace(position.Code))
                claims.Add(new Claim(PositionClaimType, position.Code.Trim()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public string CreateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }

    public DateTime GetRefreshExpiry() =>
        DateTime.UtcNow.AddDays(_settings.RefreshExpiryDays);
}
