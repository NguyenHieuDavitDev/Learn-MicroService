using NotificationService.Entities;

namespace NotificationService.Repositories;

public interface IAuditLogRepository
{
    Task<IReadOnlyList<AuditLog>> GetRecentAsync(int limit);
    Task AddAsync(AuditLog log);
}
