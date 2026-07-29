using MassTransit;
using Microsoft.Extensions.Caching.Distributed;
using NotificationService.Entities;
using NotificationService.Services;
using Shared.Cache;
using Shared.Events;

namespace NotificationService.Messaging;

public interface IAuditCacheInvalidator
{
    Task InvalidateAsync();
}

public class AuditCacheInvalidator : IAuditCacheInvalidator
{
    private static readonly int[] CommonLimits = [50, 100, 200];
    private readonly IDistributedCache _cache;

    public AuditCacheInvalidator(IDistributedCache cache) => _cache = cache;

    public Task InvalidateAsync()
    {
        var tasks = CommonLimits.Select(limit => _cache.RemoveAsync(CacheKeys.Audit.Recent(limit)));
        return Task.WhenAll(tasks);
    }
}

public static class RabbitMqSetup
{
    public static IServiceCollection AddNotificationMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMassTransit(x =>
        {
            x.AddConsumer<StudentCreatedConsumer>();
            x.AddConsumer<StudentUpdatedConsumer>();
            x.AddConsumer<StudentDeletedConsumer>();
            x.AddConsumer<ClassCreatedConsumer>();
            x.AddConsumer<ClassUpdatedConsumer>();
            x.AddConsumer<ClassDeletedConsumer>();
            x.AddConsumer<StudentEnrolledConsumer>();
            x.AddConsumer<StudentUnenrolledConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(
                    configuration["RabbitMQ:Host"] ?? "localhost",
                    configuration["RabbitMQ:VirtualHost"] ?? "/",
                    h =>
                    {
                        h.Username(configuration["RabbitMQ:Username"] ?? "guest");
                        h.Password(configuration["RabbitMQ:Password"] ?? "guest");
                    });

                cfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}

public class ClassCreatedConsumer : IConsumer<ClassCreatedEvent>
{
    private readonly IAuditLogWriter _writer;
    public ClassCreatedConsumer(IAuditLogWriter writer) => _writer = writer;

    public Task Consume(ConsumeContext<ClassCreatedEvent> context)
    {
        var e = context.Message;
        return _writer.WriteAsync(new AuditLog
        {
            EventType = "ClassCreated",
            StudentCode = e.ClassCode,
            FullName = e.Name,
            Message = $"Tạo lớp mới: {e.Name} ({e.ClassCode})",
            OccurredAt = e.OccurredAt
        });
    }
}

public class ClassUpdatedConsumer : IConsumer<ClassUpdatedEvent>
{
    private readonly IAuditLogWriter _writer;
    public ClassUpdatedConsumer(IAuditLogWriter writer) => _writer = writer;

    public Task Consume(ConsumeContext<ClassUpdatedEvent> context)
    {
        var e = context.Message;
        return _writer.WriteAsync(new AuditLog
        {
            EventType = "ClassUpdated",
            StudentCode = e.ClassCode,
            FullName = e.Name,
            Message = $"Cập nhật lớp: {e.Name} ({e.ClassCode})",
            OccurredAt = e.OccurredAt
        });
    }
}

public class ClassDeletedConsumer : IConsumer<ClassDeletedEvent>
{
    private readonly IAuditLogWriter _writer;
    public ClassDeletedConsumer(IAuditLogWriter writer) => _writer = writer;

    public Task Consume(ConsumeContext<ClassDeletedEvent> context)
    {
        var e = context.Message;
        return _writer.WriteAsync(new AuditLog
        {
            EventType = "ClassDeleted",
            StudentCode = e.ClassCode,
            FullName = e.Name,
            Message = $"Xóa lớp: {e.Name} ({e.ClassCode})",
            OccurredAt = e.OccurredAt
        });
    }
}

public class StudentEnrolledConsumer : IConsumer<StudentEnrolledEvent>
{
    private readonly IAuditLogWriter _writer;
    public StudentEnrolledConsumer(IAuditLogWriter writer) => _writer = writer;

    public Task Consume(ConsumeContext<StudentEnrolledEvent> context)
    {
        var e = context.Message;
        return _writer.WriteAsync(new AuditLog
        {
            EventType = "StudentEnrolled",
            StudentId = e.StudentId,
            StudentCode = e.ClassCode,
            FullName = e.StudentName,
            Message = $"Thêm {e.StudentName} vào lớp {e.ClassCode}",
            OccurredAt = e.OccurredAt
        });
    }
}

public class StudentUnenrolledConsumer : IConsumer<StudentUnenrolledEvent>
{
    private readonly IAuditLogWriter _writer;
    public StudentUnenrolledConsumer(IAuditLogWriter writer) => _writer = writer;

    public Task Consume(ConsumeContext<StudentUnenrolledEvent> context)
    {
        var e = context.Message;
        return _writer.WriteAsync(new AuditLog
        {
            EventType = "StudentUnenrolled",
            StudentId = e.StudentId,
            StudentCode = e.ClassCode,
            FullName = e.StudentName,
            Message = $"Xóa {e.StudentName} khỏi lớp {e.ClassCode}",
            OccurredAt = e.OccurredAt
        });
    }
}

public class StudentCreatedConsumer : IConsumer<StudentCreatedEvent>
{
    private readonly IAuditLogWriter _writer;
    private readonly ILogger<StudentCreatedConsumer> _logger;

    public StudentCreatedConsumer(IAuditLogWriter writer, ILogger<StudentCreatedConsumer> logger)
    {
        _writer = writer;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StudentCreatedEvent> context)
    {
        var evt = context.Message;
        var message = $"Học viên mới: {evt.FullName} ({evt.StudentCode}) - {evt.Email}";
        _logger.LogInformation("[RabbitMQ] StudentCreated: {Message}", message);

        await _writer.WriteAsync(new AuditLog
        {
            EventType = "StudentCreated",
            StudentId = evt.StudentId,
            StudentCode = evt.StudentCode,
            FullName = evt.FullName,
            Message = message,
            OccurredAt = evt.OccurredAt
        });
    }
}

public class StudentUpdatedConsumer : IConsumer<StudentUpdatedEvent>
{
    private readonly IAuditLogWriter _writer;
    private readonly ILogger<StudentUpdatedConsumer> _logger;

    public StudentUpdatedConsumer(IAuditLogWriter writer, ILogger<StudentUpdatedConsumer> logger)
    {
        _writer = writer;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StudentUpdatedEvent> context)
    {
        var evt = context.Message;
        var message = $"Cập nhật học viên: {evt.FullName} ({evt.StudentCode})";
        _logger.LogInformation("[RabbitMQ] StudentUpdated: {Message}", message);

        await _writer.WriteAsync(new AuditLog
        {
            EventType = "StudentUpdated",
            StudentId = evt.StudentId,
            StudentCode = evt.StudentCode,
            FullName = evt.FullName,
            Message = message,
            OccurredAt = evt.OccurredAt
        });
    }
}

public class StudentDeletedConsumer : IConsumer<StudentDeletedEvent>
{
    private readonly IAuditLogWriter _writer;
    private readonly ILogger<StudentDeletedConsumer> _logger;

    public StudentDeletedConsumer(IAuditLogWriter writer, ILogger<StudentDeletedConsumer> logger)
    {
        _writer = writer;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StudentDeletedEvent> context)
    {
        var evt = context.Message;
        var message = $"Đã xóa học viên: {evt.FullName} ({evt.StudentCode})";
        _logger.LogInformation("[RabbitMQ] StudentDeleted: {Message}", message);

        await _writer.WriteAsync(new AuditLog
        {
            EventType = "StudentDeleted",
            StudentId = evt.StudentId,
            StudentCode = evt.StudentCode,
            FullName = evt.FullName,
            Message = message,
            OccurredAt = evt.OccurredAt
        });
    }
}
