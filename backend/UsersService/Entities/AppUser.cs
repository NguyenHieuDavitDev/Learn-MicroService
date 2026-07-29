namespace UsersService.Entities;

/// <summary>Trạng thái tài khoản (TINYINT).</summary>
public static class UserStatuses
{
    public const byte Inactive = 0;
    public const byte Active = 1;
}

public class AppUser
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public byte Status { get; set; } = UserStatuses.Active;
    public bool IsLocked { get; set; }
    public int FailedLoginCount { get; set; }
    public string PasswordVersion { get; set; } = "";
    public DateTime? LastLoginAt { get; set; }
    public DateTime? LastPasswordChangedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }

    // Hồ sơ / phân quyền — dùng bởi UI và JWT (ngoài cột auth thuần)
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public int RoleId { get; set; }
    public int? StudentId { get; set; }

    public bool CanLogin =>
        !IsDeleted && !IsLocked && Status == UserStatuses.Active;
}
