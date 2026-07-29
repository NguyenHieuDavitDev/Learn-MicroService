namespace PositionsService.Entities;

/// <summary>
/// Chức vụ nghiệp vụ (khác Role — Role dùng phân quyền hệ thống).
/// Một user có thể kiêm nhiều chức vụ (UserPositions ở UsersService).
/// </summary>
public class Position
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Level { get; set; }
    public bool IsManagement { get; set; }
    /// <summary>Role hệ thống gợi ý khi chỉ chọn chức vụ (Admin/Teacher/Student).</summary>
    public string? DefaultRoleName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<PositionPermission> Permissions { get; set; } = new List<PositionPermission>();
}
