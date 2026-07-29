namespace AuthService.Dto;

public record LoginRequestDto(string Username, string Password);

public record LoginResponseDto(
    string AccessToken,
    string RefreshToken,
    Guid TokenId,
    DateTime ExpiresAt,
    DateTime RefreshExpiresAt,
    UserProfileDto User)
{
    /// <summary>Tương thích client cũ dùng field <c>token</c>.</summary>
    public string Token => AccessToken;
}

public record RefreshTokenRequestDto(string RefreshToken);

public record RefreshTokenResponseDto(
    string AccessToken,
    string RefreshToken,
    Guid TokenId,
    DateTime ExpiresAt,
    DateTime RefreshExpiresAt)
{
    public string Token => AccessToken;
}

public record UserPositionDto(Guid Id, string Code, string Name, bool IsManagement);

public record UserProfileDto(
    Guid Id,
    string Username,
    string Email,
    string FullName,
    string Role,
    int RoleId,
    byte Status,
    bool IsLocked,
    int FailedLoginCount,
    DateTime? LastLoginAt,
    DateTime? LastPasswordChangedAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    int? StudentId,
    string? StudentCode,
    string? StudentName,
    IReadOnlyList<Guid> PositionIds,
    IReadOnlyList<UserPositionDto> Positions,
    IReadOnlyList<string> PermissionCodes)
{
    public bool IsActive => Status == 1 && !IsLocked;
}

public record AuthSessionDto(
    Guid Id,
    Guid UserId,
    DateTime CreatedAt,
    DateTime ExpiredAt,
    DateTime? RevokedAt,
    bool IsCurrent,
    bool IsActive);

public record ChangePasswordRequestDto(string CurrentPassword, string NewPassword);
