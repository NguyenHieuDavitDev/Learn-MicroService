namespace PositionsService.Entities;

/// <summary>
/// Gán permission (PermissionsService) cho chức vụ — tham chiếu logic UUID.
/// </summary>
public class PositionPermission
{
    public Guid PositionId { get; set; }
    public Guid PermissionId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public Position? Position { get; set; }
}
