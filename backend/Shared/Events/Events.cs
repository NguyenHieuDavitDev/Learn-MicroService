// Events.cs — Định nghĩa message gửi qua RabbitMQ giữa các service
namespace Shared.Events;

public record ClassCreatedEvent
{
    public int ClassId { get; init; }
    public string ClassCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

public record ClassUpdatedEvent
{
    public int ClassId { get; init; }
    public string ClassCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

public record ClassDeletedEvent
{
    public int ClassId { get; init; }
    public string ClassCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

public record StudentEnrolledEvent
{
    public int ClassId { get; init; }
    public string ClassCode { get; init; } = string.Empty;
    public string ClassName { get; init; } = string.Empty;
    public int StudentId { get; init; }
    public string StudentName { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

public record StudentUnenrolledEvent
{
    public int ClassId { get; init; }
    public string ClassCode { get; init; } = string.Empty;
    public int StudentId { get; init; }
    public string StudentName { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}



public record StudentCreatedEvent
{
    public int StudentId { get; init; }
    public string StudentCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

public record StudentUpdatedEvent
{
    public int StudentId { get; init; }
    public string StudentCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}

public record StudentDeletedEvent
{
    public int StudentId { get; init; }
    public string StudentCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}



public record StudentClassChangedEvent
{
    public int StudentId { get; init; }
    public int? OldClassRoomId { get; init; }
    public int? NewClassRoomId { get; init; }
    public string? ClassCode { get; init; }
    public string? ClassName { get; init; }
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}
