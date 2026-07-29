namespace RolesService.Entities;

/// <summary>
/// Gán permission (từ PermissionsService) cho vai trò.
/// PermissionId là tham chiếu logic UUID — không FK sang PermissionsDb.
/// </summary>
public class RolePermission
{
    public int RoleId { get; set; }
    public Guid PermissionId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public AppRole Role { get; set; } = null!;
}
