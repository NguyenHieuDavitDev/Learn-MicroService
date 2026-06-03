using MassTransit;
using NotificationService.Data;
using NotificationService.Models;
using Shared.Events;

namespace NotificationService.Consumers;

public class StudentCreatedConsumer : IConsumer<StudentCreatedEvent>
{
    private readonly NotificationDbContext _db;
    private readonly ILogger<StudentCreatedConsumer> _logger;

    public StudentCreatedConsumer(NotificationDbContext db, ILogger<StudentCreatedConsumer> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StudentCreatedEvent> context)
    {
        var evt = context.Message;
        var message = $"Sinh viên mới: {evt.FullName} ({evt.StudentCode}) - {evt.Email}";

        _logger.LogInformation("[RabbitMQ] StudentCreated: {Message}", message);

        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "StudentCreated",
            StudentId = evt.StudentId,
            StudentCode = evt.StudentCode,
            FullName = evt.FullName,
            Message = message,
            OccurredAt = evt.OccurredAt
        });

        await _db.SaveChangesAsync();
    }
}

public class StudentUpdatedConsumer : IConsumer<StudentUpdatedEvent>
{
    private readonly NotificationDbContext _db;
    private readonly ILogger<StudentUpdatedConsumer> _logger;

    public StudentUpdatedConsumer(NotificationDbContext db, ILogger<StudentUpdatedConsumer> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StudentUpdatedEvent> context)
    {
        var evt = context.Message;
        var message = $"Cập nhật sinh viên: {evt.FullName} ({evt.StudentCode})";

        _logger.LogInformation("[RabbitMQ] StudentUpdated: {Message}", message);

        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "StudentUpdated",
            StudentId = evt.StudentId,
            StudentCode = evt.StudentCode,
            FullName = evt.FullName,
            Message = message,
            OccurredAt = evt.OccurredAt
        });

        await _db.SaveChangesAsync();
    }
}

public class StudentDeletedConsumer : IConsumer<StudentDeletedEvent>
{
    private readonly NotificationDbContext _db;
    private readonly ILogger<StudentDeletedConsumer> _logger;

    public StudentDeletedConsumer(NotificationDbContext db, ILogger<StudentDeletedConsumer> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<StudentDeletedEvent> context)
    {
        var evt = context.Message;
        var message = $"Đã xóa sinh viên: {evt.FullName} ({evt.StudentCode})";

        _logger.LogInformation("[RabbitMQ] StudentDeleted: {Message}", message);

        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "StudentDeleted",
            StudentId = evt.StudentId,
            StudentCode = evt.StudentCode,
            FullName = evt.FullName,
            Message = message,
            OccurredAt = evt.OccurredAt
        });

        await _db.SaveChangesAsync();
    }
}
