using NotificationService.Dto;
using NotificationService.Entities;

namespace NotificationService.Services;

public interface IAuditLogQueryService
{
    Task<IReadOnlyList<AuditLogItem>> GetRecentAsync(int limit);
}

public interface IAuditLogWriter
{
    Task WriteAsync(AuditLog log);
}
