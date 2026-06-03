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
