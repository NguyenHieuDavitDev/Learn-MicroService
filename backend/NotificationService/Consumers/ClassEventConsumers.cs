using MassTransit;
using NotificationService.Data;
using NotificationService.Models;
using Shared.Events;

namespace NotificationService.Consumers;

public class ClassCreatedConsumer : IConsumer<ClassCreatedEvent>
{
    private readonly NotificationDbContext _db;
    public ClassCreatedConsumer(NotificationDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<ClassCreatedEvent> context)
    {
        var e = context.Message;
        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "ClassCreated",
            StudentCode = e.ClassCode,
            FullName = e.Name,
            Message = $"Tạo lớp mới: {e.Name} ({e.ClassCode})",
            OccurredAt = e.OccurredAt
        });
        await _db.SaveChangesAsync();
    }
}

public class ClassUpdatedConsumer : IConsumer<ClassUpdatedEvent>
{
    private readonly NotificationDbContext _db;
    public ClassUpdatedConsumer(NotificationDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<ClassUpdatedEvent> context)
    {
        var e = context.Message;
        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "ClassUpdated",
            StudentCode = e.ClassCode,
            FullName = e.Name,
            Message = $"Cập nhật lớp: {e.Name} ({e.ClassCode})",
            OccurredAt = e.OccurredAt
        });
        await _db.SaveChangesAsync();
    }
}

public class ClassDeletedConsumer : IConsumer<ClassDeletedEvent>
{
    private readonly NotificationDbContext _db;
    public ClassDeletedConsumer(NotificationDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<ClassDeletedEvent> context)
    {
        var e = context.Message;
        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "ClassDeleted",
            StudentCode = e.ClassCode,
            FullName = e.Name,
            Message = $"Xóa lớp: {e.Name} ({e.ClassCode})",
            OccurredAt = e.OccurredAt
        });
        await _db.SaveChangesAsync();
    }
}

public class StudentEnrolledConsumer : IConsumer<StudentEnrolledEvent>
{
    private readonly NotificationDbContext _db;
    public StudentEnrolledConsumer(NotificationDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<StudentEnrolledEvent> context)
    {
        var e = context.Message;
        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "StudentEnrolled",
            StudentId = e.StudentId,
            StudentCode = e.ClassCode,
            FullName = e.StudentName,
            Message = $"Thêm {e.StudentName} vào lớp {e.ClassCode}",
            OccurredAt = e.OccurredAt
        });
        await _db.SaveChangesAsync();
    }
}

public class StudentUnenrolledConsumer : IConsumer<StudentUnenrolledEvent>
{
    private readonly NotificationDbContext _db;
    public StudentUnenrolledConsumer(NotificationDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<StudentUnenrolledEvent> context)
    {
        var e = context.Message;
        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "StudentUnenrolled",
            StudentId = e.StudentId,
            StudentCode = e.ClassCode,
            FullName = e.StudentName,
            Message = $"Xóa {e.StudentName} khỏi lớp {e.ClassCode}",
            OccurredAt = e.OccurredAt
        });
        await _db.SaveChangesAsync();
    }
}
