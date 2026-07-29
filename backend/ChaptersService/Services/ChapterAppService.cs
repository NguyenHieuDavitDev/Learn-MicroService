using ChaptersService.Dto;
using ChaptersService.Entities;
using ChaptersService.Messaging;
using ChaptersService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace ChaptersService.Services;

public interface IChapterAppService
{
    Task<List<ChapterDto>> GetAllAsync(Guid? courseId = null, byte? status = null);
    Task<PagedResultDto<ChapterDto>> GetPagedAsync(
        PagedQuery query, Guid? courseId = null, byte? status = null);
    Task<byte[]> ExportAsync(string? q, TabularFormat format, Guid? courseId = null, byte? status = null);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<(ChapterDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(ChapterDto? Result, string? Error)> CreateAsync(CreateChapterDto dto);
    Task<(ChapterDto? Result, string? Error)> UpdateAsync(Guid id, UpdateChapterDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}

public class ChapterAppService : IChapterAppService
{
    public static readonly string[] ImportHeaders =
    [
        "CourseName", "ChapterNumber", "Title", "Summary", "Content",
        "DurationMinutes", "SortOrder", "Status", "IsRequired", "Note"
    ];

    private readonly IChapterRepository _chapters;
    private readonly ICoursesApiClient _courses;

    public ChapterAppService(IChapterRepository chapters, ICoursesApiClient courses)
    {
        _chapters = chapters;
        _courses = courses;
    }

    public async Task<List<ChapterDto>> GetAllAsync(Guid? courseId = null, byte? status = null)
    {
        var list = await _chapters.GetAllAsync(courseId, status);
        return await MapListAsync(list);
    }

    public async Task<PagedResultDto<ChapterDto>> GetPagedAsync(
        PagedQuery query, Guid? courseId = null, byte? status = null)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _chapters.GetPagedAsync(page, pageSize, q, courseId, status);
        var dtos = await MapListAsync(items.ToList());
        return PagedResultDto<ChapterDto>.From(
            PagedResult<ChapterDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(
        string? q, TabularFormat format, Guid? courseId = null, byte? status = null)
    {
        var list = await _chapters.SearchAllAsync(q, courseId, status);
        var courseMap = await _courses.GetMapAsync();
        var rows = list.Select(x =>
        {
            var courseName = courseMap.TryGetValue(x.CourseId, out var c) ? c.CourseName : null;
            return (IReadOnlyList<string?>)
            [
                courseName,
                x.ChapterNumber.ToString(),
                x.Title,
                x.Summary,
                x.Content,
                x.DurationMinutes?.ToString(),
                x.SortOrder.ToString(),
                ((byte)x.Status).ToString(),
                x.IsRequired ? "1" : "0",
                x.Note,
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "Chapters");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Chapters"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Chapters");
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
                if (!TabularIO.TryGetRequired(row, "CourseName", out var courseName, out var err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "Title", out var title, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "ChapterNumber", out var numberRaw, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!int.TryParse(numberRaw, out var chapterNumber) || chapterNumber < 1)
                {
                    errors.Add(new ImportRowError(rowNumber, "ChapterNumber phải là số nguyên ≥ 1"));
                    continue;
                }

                var course = await _courses.GetByNameAsync(courseName);
                if (course is null)
                {
                    errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy khoá học '{courseName}'"));
                    continue;
                }

                var statusValue = ParseByte(TabularIO.Get(row, "Status"), (byte)ChapterStatus.Draft);
                var duration = ParseNullableInt(TabularIO.Get(row, "DurationMinutes"));
                var sortOrder = ParseNullableInt(TabularIO.Get(row, "SortOrder")) ?? chapterNumber;
                var isRequired = ParseBool(TabularIO.Get(row, "IsRequired"), defaultValue: true);

                var existing = await _chapters.GetByCourseAndNumberAsync(course.Id, chapterNumber);
                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateChapterDto(
                        course.Id, chapterNumber, title,
                        TabularIO.Get(row, "Summary"), TabularIO.Get(row, "Content"),
                        duration, sortOrder, statusValue, isRequired, TabularIO.Get(row, "Note")));
                    if (error is not null) { errors.Add(new ImportRowError(rowNumber, error)); continue; }
                    created++;
                    _ = result;
                }
                else
                {
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateChapterDto(
                        course.Id, chapterNumber, title,
                        TabularIO.Get(row, "Summary"), TabularIO.Get(row, "Content"),
                        duration, sortOrder, statusValue, isRequired, TabularIO.Get(row, "Note")));
                    if (error is not null) { errors.Add(new ImportRowError(rowNumber, error)); continue; }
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

    public async Task<(ChapterDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var entity = await _chapters.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy chương học");
        return (await MapOneAsync(entity), null);
    }

    public async Task<(ChapterDto? Result, string? Error)> CreateAsync(CreateChapterDto dto)
    {
        var (fields, course, error) = await ValidateAsync(
            dto.CourseId, dto.ChapterNumber, dto.Title, dto.Summary, dto.Content,
            dto.DurationMinutes, dto.SortOrder, dto.Status, dto.Note, excludeId: null);
        if (error is not null) return (null, error);

        var entity = new Chapter
        {
            Id = Guid.NewGuid(),
            CourseId = dto.CourseId,
            ChapterNumber = fields.ChapterNumber,
            Title = fields.Title,
            Summary = fields.Summary,
            Content = fields.Content,
            DurationMinutes = dto.DurationMinutes,
            SortOrder = fields.SortOrder,
            Status = fields.Status,
            IsRequired = dto.IsRequired,
            Note = fields.Note,
            CreatedAt = DateTime.UtcNow,
        };

        await _chapters.AddAsync(entity);
        return (ToDto(entity, course), null);
    }

    public async Task<(ChapterDto? Result, string? Error)> UpdateAsync(Guid id, UpdateChapterDto dto)
    {
        var entity = await _chapters.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy chương học");

        var (fields, course, error) = await ValidateAsync(
            dto.CourseId, dto.ChapterNumber, dto.Title, dto.Summary, dto.Content,
            dto.DurationMinutes, dto.SortOrder, dto.Status, dto.Note, excludeId: id);
        if (error is not null) return (null, error);

        entity.CourseId = dto.CourseId;
        entity.ChapterNumber = fields.ChapterNumber;
        entity.Title = fields.Title;
        entity.Summary = fields.Summary;
        entity.Content = fields.Content;
        entity.DurationMinutes = dto.DurationMinutes;
        entity.SortOrder = fields.SortOrder;
        entity.Status = fields.Status;
        entity.IsRequired = dto.IsRequired;
        entity.Note = fields.Note;

        await _chapters.UpdateAsync(entity);
        return (ToDto(entity, course), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await _chapters.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy chương học");
    }

    private async Task<(ChapterFields Fields, ExternalCourseDto? Course, string? Error)> ValidateAsync(
        Guid courseId,
        int chapterNumber,
        string title,
        string? summary,
        string? content,
        int? durationMinutes,
        int? sortOrder,
        byte status,
        string? note,
        Guid? excludeId)
    {
        if (courseId == Guid.Empty)
            return (default, null, "Khoá học không hợp lệ");

        var course = await _courses.GetByIdAsync(courseId);
        if (course is null)
            return (default, null, "Không tìm thấy khoá học (CourseId)");

        if (chapterNumber < 1 || chapterNumber > 9999)
            return (default, null, "Số chương phải từ 1 đến 9999");
        if (await _chapters.NumberExistsAsync(courseId, chapterNumber, excludeId))
            return (default, null, "Số chương đã tồn tại trong khoá học này");

        var titleValue = (title ?? "").Trim();
        if (titleValue.Length is 0 or > 200)
            return (default, null, "Tiêu đề chương không hợp lệ (1–200 ký tự)");

        if (!ChapterLabels.IsValidStatus(status))
            return (default, null, "Trạng thái chương không hợp lệ (1–3)");

        if (durationMinutes is < 0 or > 100000)
            return (default, null, "Thời lượng (phút) không hợp lệ");

        var order = sortOrder ?? chapterNumber;
        if (order < 0 || order > 999999)
            return (default, null, "Thứ tự hiển thị không hợp lệ");

        var summaryValue = Trim(summary, 500, out var summaryOk);
        if (!summaryOk) return (default, null, "Tóm tắt tối đa 500 ký tự");

        var contentValue = Trim(content, 4000, out var contentOk);
        if (!contentOk) return (default, null, "Nội dung tối đa 4000 ký tự");

        var noteValue = Trim(note, 500, out var noteOk);
        if (!noteOk) return (default, null, "Ghi chú tối đa 500 ký tự");

        return (new ChapterFields(
            chapterNumber, titleValue, summaryValue, contentValue, order,
            (ChapterStatus)status, noteValue), course, null);
    }

    private async Task<List<ChapterDto>> MapListAsync(List<Chapter> list)
    {
        var courseMap = await _courses.GetMapAsync();
        return list.Select(x =>
        {
            courseMap.TryGetValue(x.CourseId, out var course);
            return ToDto(x, course);
        }).ToList();
    }

    private async Task<ChapterDto> MapOneAsync(Chapter x)
    {
        var course = await _courses.GetByIdAsync(x.CourseId);
        return ToDto(x, course);
    }

    private static string? Trim(string? value, int maxLength, out bool valid)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        valid = trimmed is null || trimmed.Length <= maxLength;
        return trimmed;
    }

    private static ChapterDto ToDto(Chapter x, ExternalCourseDto? course) =>
        new(
            x.Id,
            x.CourseId,
            course?.CourseName,
            course?.StaffId,
            course?.StaffFullName,
            x.ChapterNumber,
            x.Title,
            x.Summary,
            x.Content,
            x.DurationMinutes,
            x.SortOrder,
            (byte)x.Status,
            ChapterLabels.StatusOf(x.Status),
            x.IsRequired,
            x.Note,
            x.CreatedAt);

    private static byte ParseByte(string? raw, byte fallback) =>
        byte.TryParse(raw, out var value) ? value : fallback;

    private static int? ParseNullableInt(string? raw) =>
        int.TryParse(raw, out var value) ? value : null;

    private static bool ParseBool(string? raw, bool defaultValue = false)
    {
        if (string.IsNullOrWhiteSpace(raw)) return defaultValue;
        var v = raw.Trim().ToLowerInvariant();
        return v is "1" or "true" or "yes" or "x" or "có" or "co";
    }

    private readonly record struct ChapterFields(
        int ChapterNumber,
        string Title,
        string? Summary,
        string? Content,
        int SortOrder,
        ChapterStatus Status,
        string? Note);
}
