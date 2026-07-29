using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Entities;

namespace NotificationService.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly NotificationDbContext _db;

    public AuditLogRepository(NotificationDbContext db) => _db = db;

    public async Task<IReadOnlyList<AuditLog>> GetRecentAsync(int limit) =>
        await _db.AuditLogs
            .OrderByDescending(l => l.OccurredAt)
            .Take(limit)
            .ToListAsync();

    public async Task AddAsync(AuditLog log)
    {
        _db.AuditLogs.Add(log);
        await _db.SaveChangesAsync();
    }
}
