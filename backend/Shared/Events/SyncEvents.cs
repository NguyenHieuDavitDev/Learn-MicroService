namespace Shared.Events;

public record StudentClassChangedEvent
{
    public int StudentId { get; init; }
    public int? OldClassRoomId { get; init; }
    public int? NewClassRoomId { get; init; }
    public string? ClassCode { get; init; }
    public string? ClassName { get; init; }
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}
