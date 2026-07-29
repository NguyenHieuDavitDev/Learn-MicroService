using MassTransit;
using Microsoft.Extensions.Caching.Distributed;
using Shared.Cache;
using Shared.Events;
using Shared.ImportExport;
using Shared.Pagination;
using ClassService.Dto;
using ClassService.Entities;
using ClassService.Messaging;
using ClassService.Repositories;

namespace ClassService.Services;

public class ClassAppService : IClassAppService
{
    public static readonly string[] ImportHeaders =
        ["ClassCode", "Name", "Description", "MaxCapacity", "Department"];

    private readonly IClassRepository _repository;
    private readonly IStudentApiClient _studentApi;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly IDistributedCache _cache;
    private readonly IClassCacheInvalidator _cacheInvalidator;

    public ClassAppService(
        IClassRepository repository,
        IStudentApiClient studentApi,
        IPublishEndpoint publishEndpoint,
        IDistributedCache cache,
        IClassCacheInvalidator cacheInvalidator)
    {
        _repository = repository;
        _studentApi = studentApi;
        _publishEndpoint = publishEndpoint;
        _cache = cache;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task<IEnumerable<ClassRoomDto>> GetAllAsync()
    {
        var cached = await _cache.GetJsonAsync<List<ClassRoomDto>>(CacheKeys.Classes.All);
        if (cached is not null) return cached;

        var classes = await _repository.GetAllAsync();
        var result = classes.Select(MapToDto).ToList();
        await _cache.SetJsonAsync(CacheKeys.Classes.All, result, CacheTtl.List);
        return result;
    }

    public async Task<PagedResultDto<ClassRoomDto>> GetPagedAsync(PagedQuery query)
    {
        var (page, pageSize, q) = query.Normalize();

        var cacheKey = CacheKeys.Classes.Paged(page, pageSize, q);
        var cached = await _cache.GetJsonAsync<PagedResultDto<ClassRoomDto>>(cacheKey);
        if (cached is not null) return cached;

        var (items, total) = await _repository.GetPagedAsync(page, pageSize, q);
        var result = PagedResultDto<ClassRoomDto>.From(
            PagedResult<ClassRoomDto>.Create(items.Select(MapToDto).ToList(), page, pageSize, total));

        await _cache.SetJsonAsync(cacheKey, result, CacheTtl.List);
        return result;
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format)
    {
        var classes = await _repository.SearchAllAsync(q);
        var rows = classes.Select(c => (IReadOnlyList<string?>)
        [
            c.ClassCode,
            c.Name,
            c.Description,
            c.MaxCapacity.ToString(),
            c.Department,
        ]);
        return TabularIO.Write(ImportHeaders, rows, format, "Classes");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Classes"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Classes");
        var created = 0;
        var updated = 0;
        var skipped = 0;
        var errors = new List<ImportRowError>();

        for (var i = 0; i < rows.Count; i++)
        {
            var rowNumber = i + 2;
            var row = rows[i];
            try
            {
                if (!TabularIO.TryGetRequired(row, "ClassCode", out var classCode, out var err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "Name", out var name, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }

                var capacityRaw = TabularIO.Get(row, "MaxCapacity", "Capacity");
                if (string.IsNullOrWhiteSpace(capacityRaw) || !int.TryParse(capacityRaw, out var capacity) || capacity <= 0)
                {
                    errors.Add(new ImportRowError(rowNumber, "MaxCapacity phải là số nguyên dương"));
                    continue;
                }

                var description = TabularIO.Get(row, "Description");
                var department = TabularIO.Get(row, "Department");

                var existing = await _repository.GetByClassCodeAsync(classCode);
                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateClassRoomDto(
                        classCode, name, description, department, capacity));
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
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateClassRoomDto(
                        classCode, name, description, department, capacity));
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

    public async Task<ClassRoomDetailDto?> GetDetailAsync(int id)
    {
        var cacheKey = CacheKeys.Classes.Detail(id);
        var cached = await _cache.GetJsonAsync<ClassRoomDetailDto>(cacheKey);
        if (cached is not null) return cached;

        var classRoom = await _repository.GetByIdWithEnrollmentsAsync(id);
        if (classRoom is null) return null;

        var students = await BuildStudentListAsync(classRoom);
        var detail = MapToDetailDto(classRoom, students);
        await _cache.SetJsonAsync(cacheKey, detail, CacheTtl.Detail);
        return detail;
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

        await _cacheInvalidator.InvalidateAsync();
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
            return (null, $"Lớp đang có {count} học viên, không thể giảm sức chứa xuống {dto.MaxCapacity}");

        await _publishEndpoint.Publish(new ClassUpdatedEvent
        {
            ClassId = updated.Id,
            ClassCode = updated.ClassCode,
            Name = updated.Name
        });

        await _cacheInvalidator.InvalidateAsync(id);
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

        await _cacheInvalidator.InvalidateAsync(id);
        return (true, null);
    }

    public async Task<(ClassRoomDetailDto? Result, string? Error)> EnrollStudentsAsync(int classId, EnrollStudentsDto dto)
    {
        var classRoom = await _repository.GetByIdWithEnrollmentsAsync(classId);
        if (classRoom is null)
            return (null, $"Không tìm thấy lớp với Id = {classId}");

        var studentIds = dto.StudentIds.Distinct().ToList();
        if (studentIds.Count == 0)
            return (null, "Danh sách học viên trống");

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
                return (null, $"Không tìm thấy học viên Id = {studentId}");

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

        await _cacheInvalidator.InvalidateAsync(classId);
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
            return (false, "Học viên không có trong lớp này");

        await _publishEndpoint.Publish(new StudentUnenrolledEvent
        {
            ClassId = classId,
            ClassCode = classRoom.ClassCode,
            StudentId = studentId,
            StudentName = student?.FullName ?? $"HV#{studentId}"
        });

        await _cacheInvalidator.InvalidateAsync(classId);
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
