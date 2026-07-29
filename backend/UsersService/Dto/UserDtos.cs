namespace UsersService.Dto;

public record UserPositionItemDto(Guid Id, string Code, string Name, bool IsManagement);

public record UserDto(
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
    IReadOnlyList<UserPositionItemDto> Positions,
    IReadOnlyList<string> PermissionCodes)
{
    /// <summary>Tương thích UI cũ: đang hoạt động khi Active và không bị khóa.</summary>
    public bool IsActive => Status == 1 && !IsLocked;
}

public record CreateUserDto(
    string Username,
    string Email,
    string Password,
    string FullName,
    string Role,
    int? StudentId,
    IReadOnlyList<Guid>? PositionIds = null,
    bool AutoAssignPositions = true);

public record UpdateUserDto(
    string? Email,
    string? FullName,
    string? Role,
    byte? Status,
    bool? IsLocked,
    bool? IsActive,
    string? NewPassword,
    int? StudentId,
    IReadOnlyList<Guid>? PositionIds = null,
    bool? AutoAssignPositions = null);

public record VerifyCredentialsDto(string Username, string Password);

public record ChangePasswordDto(string CurrentPassword, string NewPassword);

public record SyncUserDisplayDto(string? FullName, string? Email);
