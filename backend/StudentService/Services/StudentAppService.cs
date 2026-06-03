using MassTransit;
using Shared.Events;
using StudentService.DTOs;
using StudentService.Interfaces;
using StudentService.Models;

namespace StudentService.Services;

public interface IStudentAppService
{
    Task<PagedResultDto<StudentDto>> GetPagedAsync(int page, int pageSize);
    Task<StudentDto?> GetByIdAsync(int id);
    Task<string> GetNextStudentCodeAsync();
    Task<(StudentDto? Result, string? Error)> CreateAsync(CreateStudentDto dto);
    Task<(StudentDto? Result, string? Error)> UpdateAsync(int id, UpdateStudentDto dto);
    Task<(StudentDto? Result, string? Error)> UpdateClassRoomIdAsync(int id, int? classRoomId);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}

public class StudentAppService : IStudentAppService
{
    private const int MaxPageSize = 100;

    private readonly IStudentRepository _repository;
    private readonly IClassApiClient _classApi;
    private readonly IPublishEndpoint _publishEndpoint;

    public StudentAppService(
        IStudentRepository repository,
        IClassApiClient classApi,
        IPublishEndpoint publishEndpoint)
    {
        _repository = repository;
        _classApi = classApi;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<PagedResultDto<StudentDto>> GetPagedAsync(int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var (items, total) = await _repository.GetPagedAsync(page, pageSize);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return new PagedResultDto<StudentDto>(
            items.Select(MapToDto),
            page,
            pageSize,
            total,
            totalPages
        );
    }

    public async Task<StudentDto?> GetByIdAsync(int id)
    {
        var student = await _repository.GetByIdAsync(id);
        return student is null ? null : MapToDto(student);
    }

    public Task<string> GetNextStudentCodeAsync() => _repository.GetNextStudentCodeAsync();

    public async Task<(StudentDto? Result, string? Error)> CreateAsync(CreateStudentDto dto)
    {
        var studentCode = string.IsNullOrWhiteSpace(dto.StudentCode)
            ? await _repository.GetNextStudentCodeAsync()
            : dto.StudentCode.Trim();

        var existing = await _repository.GetByStudentCodeAsync(studentCode);
        if (existing is not null)
            return (null, $"Mã sinh viên '{studentCode}' đã tồn tại");

        var (classInfo, classError) = await ResolveClassInfoAsync(dto.ClassRoomId);
        if (classError is not null)
            return (null, classError);

        var student = new Student
        {
            StudentCode = studentCode,
            FullName = dto.FullName,
            Email = dto.Email,
            Phone = dto.Phone,
            DateOfBirth = dto.DateOfBirth,
            Address = dto.Address,
            ClassRoomId = dto.ClassRoomId,
            ClassCode = classInfo?.ClassCode,
            ClassName = classInfo?.Name
        };

        var created = await _repository.CreateAsync(student);

        if (dto.ClassRoomId is not null)
        {
            await _publishEndpoint.Publish(new StudentClassChangedEvent
            {
                StudentId = created.Id,
                OldClassRoomId = null,
                NewClassRoomId = dto.ClassRoomId,
                ClassCode = classInfo?.ClassCode,
                ClassName = classInfo?.Name
            });
        }

        await _publishEndpoint.Publish(new StudentCreatedEvent
        {
            StudentId = created.Id,
            StudentCode = created.StudentCode,
            FullName = created.FullName,
            Email = created.Email
        });

        return (MapToDto(created), null);
    }

    public async Task<(StudentDto? Result, string? Error)> UpdateAsync(int id, UpdateStudentDto dto)
    {
        var current = await _repository.GetByIdAsync(id);
        if (current is null)
            return (null, $"Không tìm thấy sinh viên với Id = {id}");

        var existing = await _repository.GetByStudentCodeAsync(dto.StudentCode);
        if (existing is not null && existing.Id != id)
            return (null, $"Mã sinh viên '{dto.StudentCode}' đã tồn tại");

        var (classInfo, classError) = await ResolveClassInfoAsync(dto.ClassRoomId);
        if (classError is not null)
            return (null, classError);

        var oldClassRoomId = current.ClassRoomId;

        var student = new Student
        {
            StudentCode = dto.StudentCode,
            FullName = dto.FullName,
            Email = dto.Email,
            Phone = dto.Phone,
            DateOfBirth = dto.DateOfBirth,
            Address = dto.Address,
            ClassRoomId = dto.ClassRoomId,
            ClassCode = classInfo?.ClassCode,
            ClassName = classInfo?.Name
        };

        var updated = await _repository.UpdateAsync(id, student);
        if (updated is null)
            return (null, $"Không tìm thấy sinh viên với Id = {id}");

        if (oldClassRoomId != dto.ClassRoomId)
        {
            await _publishEndpoint.Publish(new StudentClassChangedEvent
            {
                StudentId = id,
                OldClassRoomId = oldClassRoomId,
                NewClassRoomId = dto.ClassRoomId,
                ClassCode = classInfo?.ClassCode,
                ClassName = classInfo?.Name
            });
        }

        await _publishEndpoint.Publish(new StudentUpdatedEvent
        {
            StudentId = updated.Id,
            StudentCode = updated.StudentCode,
            FullName = updated.FullName,
            Email = updated.Email
        });

        return (MapToDto(updated), null);
    }

    public async Task<(StudentDto? Result, string? Error)> UpdateClassRoomIdAsync(int id, int? classRoomId)
    {
        var current = await _repository.GetByIdAsync(id);
        if (current is null)
            return (null, $"Không tìm thấy sinh viên với Id = {id}");

        if (current.ClassRoomId == classRoomId)
            return (MapToDto(current), null);

        var (classInfo, classError) = await ResolveClassInfoAsync(classRoomId);
        if (classError is not null)
            return (null, classError);

        var updated = await _repository.UpdateClassAssignmentAsync(
            id, classRoomId, classInfo?.ClassCode, classInfo?.Name);

        return (MapToDto(updated!), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var student = await _repository.GetByIdAsync(id);
        if (student is null)
            return (false, $"Không tìm thấy sinh viên với Id = {id}");

        var deleted = await _repository.DeleteAsync(id);
        if (!deleted)
            return (false, $"Không tìm thấy sinh viên với Id = {id}");

        await _publishEndpoint.Publish(new StudentDeletedEvent
        {
            StudentId = student.Id,
            StudentCode = student.StudentCode,
            FullName = student.FullName
        });

        return (true, null);
    }

    private async Task<(ExternalClassRoomDto? Info, string? Error)> ResolveClassInfoAsync(int? classRoomId)
    {
        if (classRoomId is null) return (null, null);

        var cls = await _classApi.GetByIdAsync(classRoomId.Value);
        return cls is null
            ? (null, $"Không tìm thấy lớp với Id = {classRoomId}")
            : (cls, null);
    }

    private static StudentDto MapToDto(Student student) =>
        new(
            student.Id,
            student.StudentCode,
            student.FullName,
            student.Email,
            student.Phone,
            student.DateOfBirth,
            student.Address,
            student.ClassRoomId,
            student.ClassCode,
            student.ClassName,
            student.CreatedAt,
            student.UpdatedAt
        );
}
