using Microsoft.Extensions.Configuration;

namespace Shared.Auth;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Secret { get; init; } = "StudentManagement-Dev-Secret-Key-Min32Chars!";
    public string Issuer { get; init; } = "StudentManagement";
    public string Audience { get; init; } = "StudentManagement.Client";
    public int ExpiryMinutes { get; init; } = 480;
    /// <summary>Thời hạn refresh token (ngày).</summary>
    public int RefreshExpiryDays { get; init; } = 14;

    public static JwtSettings From(IConfiguration configuration) => new()
    {
        Secret = configuration["JWT_SECRET"]
            ?? configuration[$"{SectionName}:Secret"]
            ?? "StudentManagement-Dev-Secret-Key-Min32Chars!",
        Issuer = configuration["JWT_ISSUER"]
            ?? configuration[$"{SectionName}:Issuer"]
            ?? "StudentManagement",
        Audience = configuration["JWT_AUDIENCE"]
            ?? configuration[$"{SectionName}:Audience"]
            ?? "StudentManagement.Client",
        ExpiryMinutes = int.TryParse(configuration["JWT_EXPIRY_MINUTES"], out var m) ? m : 480,
        RefreshExpiryDays = int.TryParse(configuration["JWT_REFRESH_EXPIRY_DAYS"], out var d) ? d : 14,
    };
}
