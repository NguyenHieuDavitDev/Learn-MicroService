using MassTransit;
using Microsoft.Extensions.Caching.Distributed;
using Shared.Cache;
using Shared.Events;
using Shared.ImportExport;
using Shared.Pagination;
using StudentService.Dto;
using StudentService.Entities;
using StudentService.Messaging;
using StudentService.Repositories;

namespace StudentService.Services;

public class StudentAppService : IStudentAppService
{
    public static readonly string[] ImportHeaders =
    [
        "StudentCode", "FullName", "Email", "Phone", "DateOfBirth", "Address", "ClassCode"
    ];

    private readonly IStudentRepository _repository;
    private readonly IClassApiClient _classApi;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly IDistributedCache _cache;
    private readonly IStudentCacheInvalidator _cacheInvalidator;

    public StudentAppService(
        IStudentRepository repository,
        IClassApiClient classApi,
        IPublishEndpoint publishEndpoint,
        IDistributedCache cache,
        IStudentCacheInvalidator cacheInvalidator)
    {
        _repository = repository;
        _classApi = classApi;
        _publishEndpoint = publishEndpoint;
        _cache = cache;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task<IReadOnlyList<StudentDto>> GetAllAsync()
    {
        var items = await _repository.GetAllAsync();
        return items.Select(MapToDto).ToList();
    }

    public async Task<PagedResultDto<StudentDto>> GetPagedAsync(PagedQuery query)
    {
        var (page, pageSize, q) = query.Normalize();

        var cacheKey = CacheKeys.Students.Paged(page, pageSize, q);
        var cached = await _cache.GetJsonAsync<PagedResultDto<StudentDto>>(cacheKey);
        if (cached is not null) return cached;

        var (items, total) = await _repository.GetPagedAsync(page, pageSize, q);
        var result = PagedResultDto<StudentDto>.From(
            PagedResult<StudentDto>.Create(items.Select(MapToDto).ToList(), page, pageSize, total));

        await _cache.SetJsonAsync(cacheKey, result, CacheTtl.List);
        return result;
    }

    public async Task<StudentDto?> GetByIdAsync(int id)
    {
        var cacheKey = CacheKeys.Students.ById(id);
        var cached = await _cache.GetJsonAsync<StudentDto>(cacheKey);
        if (cached is not null) return cached;

        var student = await _repository.GetByIdAsync(id);
        if (student is null) return null;

        var dto = MapToDto(student);
        await _cache.SetJsonAsync(cacheKey, dto, CacheTtl.Detail);
        return dto;
    }

    public Task<string> GetNextStudentCodeAsync() => _repository.GetNextStudentCodeAsync();

    public async Task<(StudentDto? Result, string? Error)> CreateAsync(CreateStudentDto dto)
    {
        var studentCode = string.IsNullOrWhiteSpace(dto.StudentCode)
            ? await _repository.GetNextStudentCodeAsync()
            : dto.StudentCode.Trim();

        var existing = await _repository.GetByStudentCodeAsync(studentCode);
        if (existing is not null)
            return (null, $"Mã học viên '{studentCode}' đã tồn tại");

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

        await _cacheInvalidator.InvalidateAsync();
        return (MapToDto(created), null);
    }

    public async Task<(StudentDto? Result, string? Error)> UpdateAsync(int id, UpdateStudentDto dto)
    {
        var current = await _repository.GetByIdAsync(id);
        if (current is null)
            return (null, $"Không tìm thấy học viên với Id = {id}");

        var existing = await _repository.GetByStudentCodeAsync(dto.StudentCode);
        if (existing is not null && existing.Id != id)
            return (null, $"Mã học viên '{dto.StudentCode}' đã tồn tại");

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
            return (null, $"Không tìm thấy học viên với Id = {id}");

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

        await _cacheInvalidator.InvalidateAsync(id);
        return (MapToDto(updated), null);
    }

    public async Task<(StudentDto? Result, string? Error)> UpdateClassRoomIdAsync(int id, int? classRoomId)
    {
        var current = await _repository.GetByIdAsync(id);
        if (current is null)
            return (null, $"Không tìm thấy học viên với Id = {id}");

        if (current.ClassRoomId == classRoomId)
            return (MapToDto(current), null);

        var (classInfo, classError) = await ResolveClassInfoAsync(classRoomId);
        if (classError is not null)
            return (null, classError);

        var updated = await _repository.UpdateClassAssignmentAsync(
            id, classRoomId, classInfo?.ClassCode, classInfo?.Name);

        await _cacheInvalidator.InvalidateAsync(id);
        return (MapToDto(updated!), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var student = await _repository.GetByIdAsync(id);
        if (student is null)
            return (false, $"Không tìm thấy học viên với Id = {id}");

        var deleted = await _repository.DeleteAsync(id);
        if (!deleted)
            return (false, $"Không tìm thấy học viên với Id = {id}");

        await _publishEndpoint.Publish(new StudentDeletedEvent
        {
            StudentId = student.Id,
            StudentCode = student.StudentCode,
            FullName = student.FullName
        });

        await _cacheInvalidator.InvalidateAsync(id);
        return (true, null);
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format)
    {
        var students = await _repository.SearchAllAsync(q);
        var rows = students.Select(s => (IReadOnlyList<string?>)
        [
            s.StudentCode,
            s.FullName,
            s.Email,
            s.Phone,
            s.DateOfBirth.ToString("yyyy-MM-dd"),
            s.Address,
            s.ClassCode,
        ]);
        return TabularIO.Write(ImportHeaders, rows, format, "Students");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Students"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Students");
        var classes = (await _classApi.GetAllAsync()).ToList();
        var classByCode = classes
            .GroupBy(c => c.ClassCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var created = 0;
        var updated = 0;
        var skipped = 0;
        var errors = new List<ImportRowError>();

        for (var i = 0; i < rows.Count; i++)
        {
            var rowNumber = i + 2; // header = 1
            var row = rows[i];
            try
            {
                if (!TabularIO.TryGetRequired(row, "FullName", out var fullName, out var err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "Email", out var email, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }

                var dobRaw = TabularIO.Get(row, "DateOfBirth");
                if (string.IsNullOrWhiteSpace(dobRaw) || !DateOnly.TryParse(dobRaw, out var dob))
                {
                    errors.Add(new ImportRowError(rowNumber, "DateOfBirth không hợp lệ (yyyy-MM-dd)"));
                    continue;
                }

                int? classRoomId = null;
                var classCode = TabularIO.Get(row, "ClassCode");
                if (!string.IsNullOrWhiteSpace(classCode))
                {
                    if (!classByCode.TryGetValue(classCode, out var cls))
                    {
                        errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy lớp '{classCode}'"));
                        continue;
                    }
                    classRoomId = cls.Id;
                }

                var code = TabularIO.Get(row, "StudentCode");
                var phone = TabularIO.Get(row, "Phone");
                var address = TabularIO.Get(row, "Address");

                var existing = string.IsNullOrWhiteSpace(code)
                    ? null
                    : await _repository.GetByStudentCodeAsync(code);

                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateStudentDto(
                        code, fullName, email, phone, dob, address, classRoomId));
                    if (error is not null)
                    {
                        errors.Add(new ImportRowError(rowNumber, error));
                        continue;
                    }
                    created++;
                    _ = result;
                }
                else
                {
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateStudentDto(
                        existing.StudentCode, fullName, email, phone, dob, address, classRoomId));
                    if (error is not null)
                    {
                        errors.Add(new ImportRowError(rowNumber, error));
                        continue;
                    }
                    updated++;
                    _ = result;
                }
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError(rowNumber, ex.Message));
                skipped++;
            }
        }

        return new ImportResult(created, updated, skipped, errors);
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
