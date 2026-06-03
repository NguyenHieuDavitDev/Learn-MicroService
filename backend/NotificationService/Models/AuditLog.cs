namespace NotificationService.Models;

public class AuditLog
{
    public int Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public int StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
