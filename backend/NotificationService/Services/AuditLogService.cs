using Microsoft.Extensions.Caching.Distributed;
using NotificationService.Dto;
using NotificationService.Entities;
using NotificationService.Messaging;
using NotificationService.Repositories;
using Shared.Cache;

namespace NotificationService.Services;

public class AuditLogQueryService : IAuditLogQueryService
{
    private readonly IAuditLogRepository _repository;
    private readonly IDistributedCache _cache;

    public AuditLogQueryService(IAuditLogRepository repository, IDistributedCache cache)
    {
        _repository = repository;
        _cache = cache;
    }

    public async Task<IReadOnlyList<AuditLogItem>> GetRecentAsync(int limit)
    {
        limit = Math.Clamp(limit, 1, 200);
        var cacheKey = CacheKeys.Audit.Recent(limit);
        var cached = await _cache.GetJsonAsync<List<AuditLogItem>>(cacheKey);
        if (cached is not null) return cached;

        var logs = await _repository.GetRecentAsync(limit);
        var items = logs.Select(l => new AuditLogItem(
            l.Id, l.EventType, l.StudentId, l.StudentCode,
            l.FullName, l.Message, l.OccurredAt, l.CreatedAt)).ToList();

        await _cache.SetJsonAsync(cacheKey, items, CacheTtl.AuditLog);
        return items;
    }
}

public class AuditLogWriter : IAuditLogWriter
{
    private readonly IAuditLogRepository _repository;
    private readonly IAuditCacheInvalidator _cacheInvalidator;

    public AuditLogWriter(IAuditLogRepository repository, IAuditCacheInvalidator cacheInvalidator)
    {
        _repository = repository;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task WriteAsync(AuditLog log)
    {
        await _repository.AddAsync(log);
        await _cacheInvalidator.InvalidateAsync();
    }
}
