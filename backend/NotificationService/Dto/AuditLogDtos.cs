namespace NotificationService.Dto;

public record AuditLogItem(
    int Id,
    string EventType,
    int StudentId,
    string StudentCode,
    string FullName,
    string Message,
    DateTime OccurredAt,
    DateTime CreatedAt);
