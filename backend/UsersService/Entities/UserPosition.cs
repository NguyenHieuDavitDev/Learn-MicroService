namespace UsersService.Entities;

/// <summary>
/// User kiêm nhiều chức vụ (PositionId tham chiếu logic sang PositionsDb).
/// </summary>
public class UserPosition
{
    public Guid UserId { get; set; }
    public Guid PositionId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public AppUser? User { get; set; }
}
