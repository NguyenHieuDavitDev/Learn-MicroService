using LessonsService.Dto;
using LessonsService.Entities;
using LessonsService.Messaging;
using LessonsService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace LessonsService.Services;

public interface ILessonAppService
{
    Task<List<LessonDto>> GetAllAsync(Guid? chapterId = null, byte? status = null);
    Task<PagedResultDto<LessonDto>> GetPagedAsync(
        PagedQuery query, Guid? chapterId = null, byte? status = null);
    Task<byte[]> ExportAsync(string? q, TabularFormat format, Guid? chapterId, byte? status);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<(LessonDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(LessonDto? Result, string? Error)> CreateAsync(CreateLessonDto dto);
    Task<(LessonDto? Result, string? Error)> UpdateAsync(Guid id, UpdateLessonDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}

public class LessonAppService(
    ILessonRepository lessons,
    IChaptersApiClient chapters) : ILessonAppService
{
    public static readonly string[] ImportHeaders =
    [
        "ChapterId", "LessonNumber", "Title", "Summary", "Content", "VideoUrl",
        "MaterialUrl", "DurationMinutes", "SortOrder", "Status", "IsPreview",
        "IsRequired", "Note"
    ];

    public async Task<List<LessonDto>> GetAllAsync(Guid? chapterId = null, byte? status = null) =>
        await MapListAsync(await lessons.GetAllAsync(chapterId, status));

    public async Task<PagedResultDto<LessonDto>> GetPagedAsync(
        PagedQuery query, Guid? chapterId = null, byte? status = null)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await lessons.GetPagedAsync(page, pageSize, q, chapterId, status);
        var dtos = await MapListAsync(items.ToList());
        return PagedResultDto<LessonDto>.From(
            PagedResult<LessonDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(
        string? q, TabularFormat format, Guid? chapterId, byte? status)
    {
        var list = await lessons.SearchAllAsync(q, chapterId, status);
        var rows = list.Select(x => (IReadOnlyList<string?>)
        [
            x.ChapterId.ToString(),
            x.LessonNumber.ToString(),
            x.Title,
            x.Summary,
            x.Content,
            x.VideoUrl,
            x.MaterialUrl,
            x.DurationMinutes?.ToString(),
            x.SortOrder.ToString(),
            ((byte)x.Status).ToString(),
            x.IsPreview ? "1" : "0",
            x.IsRequired ? "1" : "0",
            x.Note,
        ]);
        return TabularIO.Write(ImportHeaders, rows, format, "Lessons");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Lessons"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Lessons");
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
                if (!TabularIO.TryGetRequired(row, "ChapterId", out var chapterRaw, out var error)
                    || !Guid.TryParse(chapterRaw, out var chapterId))
                {
                    errors.Add(new ImportRowError(rowNumber, error ?? "ChapterId không hợp lệ"));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "LessonNumber", out var numberRaw, out error)
                    || !int.TryParse(numberRaw, out var lessonNumber))
                {
                    errors.Add(new ImportRowError(rowNumber, error ?? "LessonNumber không hợp lệ"));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "Title", out var title, out error))
                {
                    errors.Add(new ImportRowError(rowNumber, error!));
                    continue;
                }

                var status = ParseByte(TabularIO.Get(row, "Status"), (byte)LessonStatus.Draft);
                var dto = new UpdateLessonDto(
                    chapterId,
                    lessonNumber,
                    title,
                    TabularIO.Get(row, "Summary"),
                    TabularIO.Get(row, "Content"),
                    TabularIO.Get(row, "VideoUrl"),
                    TabularIO.Get(row, "MaterialUrl"),
                    ParseNullableInt(TabularIO.Get(row, "DurationMinutes")),
                    ParseNullableInt(TabularIO.Get(row, "SortOrder")),
                    status,
                    ParseBool(TabularIO.Get(row, "IsPreview")),
                    ParseBool(TabularIO.Get(row, "IsRequired"), true),
                    TabularIO.Get(row, "Note"));

                var existing = await lessons.GetByChapterAndNumberAsync(chapterId, lessonNumber);
                if (existing is null)
                {
                    var (result, createError) = await CreateAsync(new CreateLessonDto(
                        dto.ChapterId, dto.LessonNumber, dto.Title, dto.Summary, dto.Content,
                        dto.VideoUrl, dto.MaterialUrl, dto.DurationMinutes, dto.SortOrder,
                        dto.Status, dto.IsPreview, dto.IsRequired, dto.Note));
                    if (createError is not null)
                    {
                        errors.Add(new ImportRowError(rowNumber, createError));
                        continue;
                    }
                    _ = result;
                    created++;
                }
                else
                {
                    var (result, updateError) = await UpdateAsync(existing.Id, dto);
                    if (updateError is not null)
                    {
                        errors.Add(new ImportRowError(rowNumber, updateError));
                        continue;
                    }
                    _ = result;
                    updated++;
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

    public async Task<(LessonDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var entity = await lessons.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy bài học");
        return (ToDto(entity, await chapters.GetByIdAsync(entity.ChapterId)), null);
    }

    public async Task<(LessonDto? Result, string? Error)> CreateAsync(CreateLessonDto dto)
    {
        var (fields, chapter, error) = await ValidateAsync(
            dto.ChapterId, dto.LessonNumber, dto.Title, dto.Summary, dto.Content,
            dto.VideoUrl, dto.MaterialUrl, dto.DurationMinutes, dto.SortOrder,
            dto.Status, dto.Note, null);
        if (error is not null) return (null, error);

        var entity = new Lesson
        {
            Id = Guid.NewGuid(),
            ChapterId = dto.ChapterId,
            LessonNumber = dto.LessonNumber,
            Title = fields.Title,
            Summary = fields.Summary,
            Content = fields.Content,
            VideoUrl = fields.VideoUrl,
            MaterialUrl = fields.MaterialUrl,
            DurationMinutes = dto.DurationMinutes,
            SortOrder = fields.SortOrder,
            Status = fields.Status,
            IsPreview = dto.IsPreview,
            IsRequired = dto.IsRequired,
            Note = fields.Note,
            CreatedAt = DateTime.UtcNow,
        };
        await lessons.AddAsync(entity);
        return (ToDto(entity, chapter), null);
    }

    public async Task<(LessonDto? Result, string? Error)> UpdateAsync(
        Guid id, UpdateLessonDto dto)
    {
        var entity = await lessons.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy bài học");

        var (fields, chapter, error) = await ValidateAsync(
            dto.ChapterId, dto.LessonNumber, dto.Title, dto.Summary, dto.Content,
            dto.VideoUrl, dto.MaterialUrl, dto.DurationMinutes, dto.SortOrder,
            dto.Status, dto.Note, id);
        if (error is not null) return (null, error);

        entity.ChapterId = dto.ChapterId;
        entity.LessonNumber = dto.LessonNumber;
        entity.Title = fields.Title;
        entity.Summary = fields.Summary;
        entity.Content = fields.Content;
        entity.VideoUrl = fields.VideoUrl;
        entity.MaterialUrl = fields.MaterialUrl;
        entity.DurationMinutes = dto.DurationMinutes;
        entity.SortOrder = fields.SortOrder;
        entity.Status = fields.Status;
        entity.IsPreview = dto.IsPreview;
        entity.IsRequired = dto.IsRequired;
        entity.Note = fields.Note;
        await lessons.UpdateAsync(entity);
        return (ToDto(entity, chapter), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id) =>
        await lessons.DeleteAsync(id)
            ? (true, null)
            : (false, "Không tìm thấy bài học");

    private async Task<(LessonFields Fields, ExternalChapterDto? Chapter, string? Error)>
        ValidateAsync(
            Guid chapterId, int lessonNumber, string title, string? summary,
            string? content, string? videoUrl, string? materialUrl,
            int? durationMinutes, int? sortOrder, byte status, string? note,
            Guid? excludeId)
    {
        if (chapterId == Guid.Empty) return (default, null, "Chương học không hợp lệ");
        var chapter = await chapters.GetByIdAsync(chapterId);
        if (chapter is null) return (default, null, "Không tìm thấy chương học (ChapterId)");
        if (lessonNumber is < 1 or > 9999)
            return (default, null, "Số bài học phải từ 1 đến 9999");
        if (await lessons.NumberExistsAsync(chapterId, lessonNumber, excludeId))
            return (default, null, "Số bài học đã tồn tại trong chương này");

        var titleValue = (title ?? "").Trim();
        if (titleValue.Length is 0 or > 200)
            return (default, null, "Tiêu đề bài học không hợp lệ (1–200 ký tự)");
        if (!LessonLabels.IsValidStatus(status))
            return (default, null, "Trạng thái bài học không hợp lệ (1–3)");
        if (durationMinutes is < 0 or > 100000)
            return (default, null, "Thời lượng không hợp lệ");

        var order = sortOrder ?? lessonNumber;
        if (order is < 0 or > 999999)
            return (default, null, "Thứ tự hiển thị không hợp lệ");

        var summaryValue = Trim(summary, 500, out var summaryOk);
        var contentValue = Trim(content, 8000, out var contentOk);
        var videoValue = Trim(videoUrl, 500, out var videoOk);
        var materialValue = Trim(materialUrl, 500, out var materialOk);
        var noteValue = Trim(note, 500, out var noteOk);
        if (!summaryOk) return (default, null, "Tóm tắt tối đa 500 ký tự");
        if (!contentOk) return (default, null, "Nội dung tối đa 8000 ký tự");
        if (!videoOk || !materialOk) return (default, null, "URL tối đa 500 ký tự");
        if (!noteOk) return (default, null, "Ghi chú tối đa 500 ký tự");

        return (new LessonFields(
            titleValue, summaryValue, contentValue, videoValue, materialValue,
            order, (LessonStatus)status, noteValue), chapter, null);
    }

    private async Task<List<LessonDto>> MapListAsync(List<Lesson> list)
    {
        var chapterMap = await chapters.GetMapAsync();
        return list.Select(x =>
        {
            chapterMap.TryGetValue(x.ChapterId, out var chapter);
            return ToDto(x, chapter);
        }).ToList();
    }

    private static LessonDto ToDto(Lesson x, ExternalChapterDto? chapter) =>
        new(
            x.Id, x.ChapterId, chapter?.Title, chapter?.CourseId, chapter?.CourseName,
            chapter?.StaffId, chapter?.StaffFullName, x.LessonNumber, x.Title,
            x.Summary, x.Content, x.VideoUrl, x.MaterialUrl, x.DurationMinutes,
            x.SortOrder, (byte)x.Status, LessonLabels.StatusOf(x.Status),
            x.IsPreview, x.IsRequired, x.Note, x.CreatedAt);

    private static string? Trim(string? value, int maxLength, out bool valid)
    {
        var result = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        valid = result is null || result.Length <= maxLength;
        return result;
    }

    private static byte ParseByte(string? raw, byte fallback) =>
        byte.TryParse(raw, out var value) ? value : fallback;

    private static int? ParseNullableInt(string? raw) =>
        int.TryParse(raw, out var value) ? value : null;

    private static bool ParseBool(string? raw, bool fallback = false)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        return raw.Trim().ToLowerInvariant() is "1" or "true" or "yes" or "x" or "có" or "co";
    }

    private readonly record struct LessonFields(
        string Title,
        string? Summary,
        string? Content,
        string? VideoUrl,
        string? MaterialUrl,
        int SortOrder,
        LessonStatus Status,
        string? Note);
}
