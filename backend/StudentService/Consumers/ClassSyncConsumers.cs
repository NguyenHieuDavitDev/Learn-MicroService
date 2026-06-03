using MassTransit;
using Shared.Events;
using StudentService.Interfaces;
using StudentService.Services;

namespace StudentService.Consumers;

public class StudentEnrolledSyncConsumer : IConsumer<StudentEnrolledEvent>
{
    private readonly IStudentRepository _repository;

    public StudentEnrolledSyncConsumer(IStudentRepository repository) => _repository = repository;

    public async Task Consume(ConsumeContext<StudentEnrolledEvent> context)
    {
        var e = context.Message;
        var student = await _repository.GetByIdAsync(e.StudentId);
        if (student is null || student.ClassRoomId == e.ClassId) return;

        await _repository.UpdateClassAssignmentAsync(e.StudentId, e.ClassId, e.ClassCode, e.ClassName);
    }
}

public class StudentUnenrolledSyncConsumer : IConsumer<StudentUnenrolledEvent>
{
    private readonly IStudentRepository _repository;

    public StudentUnenrolledSyncConsumer(IStudentRepository repository) => _repository = repository;

    public async Task Consume(ConsumeContext<StudentUnenrolledEvent> context)
    {
        var e = context.Message;
        var student = await _repository.GetByIdAsync(e.StudentId);
        if (student is null || student.ClassRoomId != e.ClassId) return;

        await _repository.UpdateClassAssignmentAsync(e.StudentId, null, null, null);
    }
}

public class ClassUpdatedSyncConsumer : IConsumer<ClassUpdatedEvent>
{
    private readonly IStudentRepository _repository;
    private readonly IClassApiClient _classApi;

    public ClassUpdatedSyncConsumer(IStudentRepository repository, IClassApiClient classApi)
    {
        _repository = repository;
        _classApi = classApi;
    }

    public async Task Consume(ConsumeContext<ClassUpdatedEvent> context)
    {
        var e = context.Message;
        await _repository.UpdateClassInfoByClassRoomIdAsync(e.ClassId, e.ClassCode, e.Name);
        _classApi.Invalidate(e.ClassId);
    }
}

public class ClassDeletedSyncConsumer : IConsumer<ClassDeletedEvent>
{
    private readonly IStudentRepository _repository;
    private readonly IClassApiClient _classApi;

    public ClassDeletedSyncConsumer(IStudentRepository repository, IClassApiClient classApi)
    {
        _repository = repository;
        _classApi = classApi;
    }

    public async Task Consume(ConsumeContext<ClassDeletedEvent> context)
    {
        var e = context.Message;
        await _repository.ClearClassByClassRoomIdAsync(e.ClassId);
        _classApi.Invalidate(e.ClassId);
    }
}
