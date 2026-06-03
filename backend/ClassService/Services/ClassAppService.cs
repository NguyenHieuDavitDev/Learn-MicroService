using MassTransit;
using Shared.Events;
using ClassService.DTOs;
using ClassService.Interfaces;
using ClassService.Models;
using ClassService.Services;

namespace ClassService.Services;

public interface IClassAppService
{
    Task<IEnumerable<ClassRoomDto>> GetAllAsync();
    Task<ClassRoomDetailDto?> GetDetailAsync(int id);
    Task<(ClassRoomDto? Result, string? Error)> CreateAsync(CreateClassRoomDto dto);
    Task<(ClassRoomDto? Result, string? Error)> UpdateAsync(int id, UpdateClassRoomDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
    Task<(ClassRoomDetailDto? Result, string? Error)> EnrollStudentsAsync(int classId, EnrollStudentsDto dto);
    Task<(bool Success, string? Error)> UnenrollStudentAsync(int classId, int studentId);
}

public class ClassAppService : IClassAppService
{
    private readonly IClassRepository _repository;
    private readonly IStudentApiClient _studentApi;
    private readonly IPublishEndpoint _publishEndpoint;

    public ClassAppService(IClassRepository repository, IStudentApiClient studentApi, IPublishEndpoint publishEndpoint)
    {
        _repository = repository;
        _studentApi = studentApi;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<IEnumerable<ClassRoomDto>> GetAllAsync()
    {
        var classes = await _repository.GetAllAsync();
        return classes.Select(MapToDto);
    }

    public async Task<ClassRoomDetailDto?> GetDetailAsync(int id)
    {
        var classRoom = await _repository.GetByIdWithEnrollmentsAsync(id);
        if (classRoom is null) return null;

        var students = await BuildStudentListAsync(classRoom);
        return MapToDetailDto(classRoom, students);
    }

    public async Task<(ClassRoomDto? Result, string? Error)> CreateAsync(CreateClassRoomDto dto)
    {
        var existing = await _repository.GetByClassCodeAsync(dto.ClassCode);
        if (existing is not null)
            return (null, $"Mã lớp '{dto.ClassCode}' đã tồn tại");

        var classRoom = new ClassRoom
        {
            ClassCode = dto.ClassCode,
            Name = dto.Name,
            Description = dto.Description,
            Department = dto.Department,
            MaxCapacity = dto.MaxCapacity
        };

        var created = await _repository.CreateAsync(classRoom);

        await _publishEndpoint.Publish(new ClassCreatedEvent
        {
            ClassId = created.Id,
            ClassCode = created.ClassCode,
            Name = created.Name
        });

        return (MapToDto(created), null);
    }

    public async Task<(ClassRoomDto? Result, string? Error)> UpdateAsync(int id, UpdateClassRoomDto dto)
    {
        var existing = await _repository.GetByClassCodeAsync(dto.ClassCode);
        if (existing is not null && existing.Id != id)
            return (null, $"Mã lớp '{dto.ClassCode}' đã tồn tại");

        var classRoom = new ClassRoom
        {
            ClassCode = dto.ClassCode,
            Name = dto.Name,
            Description = dto.Description,
            Department = dto.Department,
            MaxCapacity = dto.MaxCapacity
        };

        var updated = await _repository.UpdateAsync(id, classRoom);
        if (updated is null)
            return (null, $"Không tìm thấy lớp với Id = {id}");

        var count = await _repository.GetEnrollmentCountAsync(id);
        if (count > dto.MaxCapacity)
            return (null, $"Lớp đang có {count} sinh viên, không thể giảm sức chứa xuống {dto.MaxCapacity}");

        await _publishEndpoint.Publish(new ClassUpdatedEvent
        {
            ClassId = updated.Id,
            ClassCode = updated.ClassCode,
            Name = updated.Name
        });

        var withEnrollments = await _repository.GetByIdWithEnrollmentsAsync(id);
        return (MapToDto(withEnrollments!), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var classRoom = await _repository.GetByIdAsync(id);
        if (classRoom is null)
            return (false, $"Không tìm thấy lớp với Id = {id}");

        var deleted = await _repository.DeleteAsync(id);
        if (!deleted) return (false, "Xóa lớp thất bại");

        await _publishEndpoint.Publish(new ClassDeletedEvent
        {
            ClassId = classRoom.Id,
            ClassCode = classRoom.ClassCode,
            Name = classRoom.Name
        });

        return (true, null);
    }

    public async Task<(ClassRoomDetailDto? Result, string? Error)> EnrollStudentsAsync(int classId, EnrollStudentsDto dto)
    {
        var classRoom = await _repository.GetByIdWithEnrollmentsAsync(classId);
        if (classRoom is null)
            return (null, $"Không tìm thấy lớp với Id = {classId}");

        var studentIds = dto.StudentIds.Distinct().ToList();
        if (studentIds.Count == 0)
            return (null, "Danh sách sinh viên trống");

        var currentCount = classRoom.Enrollments.Count;
        var newCount = studentIds.Count(id => classRoom.Enrollments.All(e => e.StudentId != id));
        if (currentCount + newCount > classRoom.MaxCapacity)
            return (null, $"Lớp chỉ còn {classRoom.MaxCapacity - currentCount} chỗ trống");

        foreach (var studentId in studentIds)
        {
            if (await _repository.IsStudentEnrolledAsync(classId, studentId))
                continue;

            var student = await _studentApi.GetByIdAsync(studentId);
            if (student is null)
                return (null, $"Không tìm thấy sinh viên Id = {studentId}");

            var enrolledElsewhere = await _repository.GetClassIdByStudentIdAsync(studentId);
            if (enrolledElsewhere is not null && enrolledElsewhere != classId)
                await _repository.UnenrollStudentAsync(enrolledElsewhere.Value, studentId);

            await _repository.EnrollStudentAsync(classId, studentId);

            await _publishEndpoint.Publish(new StudentEnrolledEvent
            {
                ClassId = classId,
                ClassCode = classRoom.ClassCode,
                ClassName = classRoom.Name,
                StudentId = studentId,
                StudentName = student.FullName
            });
        }

        return (await GetDetailAsync(classId), null);
    }

    public async Task<(bool Success, string? Error)> UnenrollStudentAsync(int classId, int studentId)
    {
        var classRoom = await _repository.GetByIdAsync(classId);
        if (classRoom is null)
            return (false, $"Không tìm thấy lớp với Id = {classId}");

        var student = await _studentApi.GetByIdAsync(studentId);
        var removed = await _repository.UnenrollStudentAsync(classId, studentId);
        if (!removed)
            return (false, "Sinh viên không có trong lớp này");

        await _publishEndpoint.Publish(new StudentUnenrolledEvent
        {
            ClassId = classId,
            ClassCode = classRoom.ClassCode,
            StudentId = studentId,
            StudentName = student?.FullName ?? $"SV#{studentId}"
        });

        return (true, null);
    }

    private async Task<IEnumerable<ClassStudentDto>> BuildStudentListAsync(ClassRoom classRoom)
    {
        if (classRoom.Enrollments.Count == 0) return [];

        var allStudents = (await _studentApi.GetAllAsync()).ToDictionary(s => s.Id);
        return classRoom.Enrollments
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e =>
            {
                allStudents.TryGetValue(e.StudentId, out var s);
                return new ClassStudentDto(
                    e.StudentId,
                    s?.StudentCode ?? "—",
                    s?.FullName ?? "Không tìm thấy",
                    s?.Email ?? "—",
                    s?.Phone,
                    e.EnrolledAt
                );
            });
    }

    private static ClassRoomDto MapToDto(ClassRoom c) =>
        new(c.Id, c.ClassCode, c.Name, c.Description, c.Department, c.MaxCapacity,
            c.Enrollments?.Count ?? 0, c.CreatedAt, c.UpdatedAt);

    private static ClassRoomDetailDto MapToDetailDto(ClassRoom c, IEnumerable<ClassStudentDto> students) =>
        new(c.Id, c.ClassCode, c.Name, c.Description, c.Department, c.MaxCapacity,
            c.Enrollments.Count, c.CreatedAt, c.UpdatedAt, students);
}
