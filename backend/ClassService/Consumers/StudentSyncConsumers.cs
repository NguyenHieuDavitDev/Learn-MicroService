using MassTransit;
using Shared.Events;
using ClassService.Interfaces;

namespace ClassService.Consumers;

public class StudentClassChangedConsumer : IConsumer<StudentClassChangedEvent>
{
    private readonly IClassRepository _repository;

    public StudentClassChangedConsumer(IClassRepository repository) => _repository = repository;

    public async Task Consume(ConsumeContext<StudentClassChangedEvent> context)
    {
        var e = context.Message;

        if (e.OldClassRoomId is not null)
            await _repository.UnenrollStudentAsync(e.OldClassRoomId.Value, e.StudentId);

        if (e.NewClassRoomId is null) return;

        var enrolledElsewhere = await _repository.GetClassIdByStudentIdAsync(e.StudentId);
        if (enrolledElsewhere is not null && enrolledElsewhere != e.NewClassRoomId)
            await _repository.UnenrollStudentAsync(enrolledElsewhere.Value, e.StudentId);

        if (!await _repository.IsStudentEnrolledAsync(e.NewClassRoomId.Value, e.StudentId))
            await _repository.EnrollStudentAsync(e.NewClassRoomId.Value, e.StudentId);
    }
}

public class StudentDeletedEnrollmentConsumer : IConsumer<StudentDeletedEvent>
{
    private readonly IClassRepository _repository;

    public StudentDeletedEnrollmentConsumer(IClassRepository repository) => _repository = repository;

    public async Task Consume(ConsumeContext<StudentDeletedEvent> context)
    {
        var classId = await _repository.GetClassIdByStudentIdAsync(context.Message.StudentId);
        if (classId is not null)
            await _repository.UnenrollStudentAsync(classId.Value, context.Message.StudentId);
    }
}
