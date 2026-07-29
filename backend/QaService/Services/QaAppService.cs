using QaService.Dto;
using QaService.Entities;
using QaService.Messaging;
using QaService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace QaService.Services;

public interface IQaAppService
{
    Task<List<QaItemDto>> GetAllAsync(Guid? askerId = null, byte? category = null, byte? status = null);
    Task<PagedResultDto<QaItemDto>> GetPagedAsync(
        PagedQuery query, Guid? askerId = null, byte? category = null, byte? status = null,
        bool? isFeatured = null, bool? isPublic = null);
    Task<byte[]> ExportAsync(
        string? q, TabularFormat format, Guid? askerId = null, byte? category = null,
        byte? status = null, bool? isFeatured = null, bool? isPublic = null);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<(QaItemDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(QaItemDto? Result, string? Error)> CreateAsync(CreateQaItemDto dto);
    Task<(QaItemDto? Result, string? Error)> UpdateAsync(Guid id, UpdateQaItemDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}

public class QaAppService(IQaRepository qa, IUsersApiClient users) : IQaAppService
{
    public static readonly string[] ImportHeaders =
    [
        "AskerUsername", "ResponderUsername", "Question", "Answer", "Category",
        "Status", "SortOrder", "IsFeatured", "IsPublic", "Tags", "Note"
    ];

    public async Task<List<QaItemDto>> GetAllAsync(
        Guid? askerId = null, byte? category = null, byte? status = null) =>
        await MapListAsync(await qa.GetAllAsync(askerId, category, status));

    public async Task<PagedResultDto<QaItemDto>> GetPagedAsync(
        PagedQuery query, Guid? askerId = null, byte? category = null, byte? status = null,
        bool? isFeatured = null, bool? isPublic = null)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await qa.GetPagedAsync(
            page, pageSize, q, askerId, category, status, isFeatured, isPublic);
        return PagedResultDto<QaItemDto>.From(
            PagedResult<QaItemDto>.Create(await MapListAsync(items.ToList()), page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(
        string? q, TabularFormat format, Guid? askerId = null, byte? category = null,
        byte? status = null, bool? isFeatured = null, bool? isPublic = null)
    {
        var list = await qa.SearchAllAsync(q, askerId, category, status, isFeatured, isPublic);
        var userById = (await users.GetAllAsync()).ToDictionary(u => u.Id);
        var rows = list.Select(x =>
        {
            var asker = userById.TryGetValue(x.AskerId, out var a) ? a.Username : null;
            var responder = x.ResponderId is Guid rid && userById.TryGetValue(rid, out var r)
                ? r.Username : null;
            return (IReadOnlyList<string?>)
            [
                asker, responder, x.Question, x.Answer,
                ((byte)x.Category).ToString(), ((byte)x.Status).ToString(),
                x.SortOrder.ToString(), x.IsFeatured ? "1" : "0", x.IsPublic ? "1" : "0",
                x.Tags, x.Note,
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "QaItems");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "QaItems"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "QaItems");
        var created = 0;
        var skipped = 0;
        var errors = new List<ImportRowError>();

        for (var i = 0; i < rows.Count; i++)
        {
            var rowNumber = i + 2;
            var row = rows[i];
            try
            {
                if (!TabularIO.TryGetRequired(row, "AskerUsername", out var askerUsername, out var err)
                    || !TabularIO.TryGetRequired(row, "Question", out var question, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }

                var asker = await users.GetByUsernameAsync(askerUsername);
                if (asker is null)
                {
                    errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy người hỏi '{askerUsername}'"));
                    continue;
                }

                Guid? responderId = null;
                var responderUsername = TabularIO.Get(row, "ResponderUsername");
                if (!string.IsNullOrWhiteSpace(responderUsername))
                {
                    var responder = await users.GetByUsernameAsync(responderUsername);
                    if (responder is null)
                    {
                        errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy người trả lời '{responderUsername}'"));
                        continue;
                    }
                    responderId = responder.Id;
                }

                var (result, error) = await CreateAsync(new CreateQaItemDto(
                    asker.Id, responderId, question, TabularIO.Get(row, "Answer"),
                    ParseByte(TabularIO.Get(row, "Category"), (byte)QaCategory.General),
                    ParseByte(TabularIO.Get(row, "Status"), (byte)QaStatus.Pending),
                    ParseNullableInt(TabularIO.Get(row, "SortOrder")),
                    ParseBool(TabularIO.Get(row, "IsFeatured")),
                    ParseBool(TabularIO.Get(row, "IsPublic"), true),
                    TabularIO.Get(row, "Tags"), TabularIO.Get(row, "Note")));
                if (error is not null) { errors.Add(new ImportRowError(rowNumber, error)); continue; }
                created++;
                _ = result;
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError(rowNumber, ex.Message));
                skipped++;
            }
        }

        return new ImportResult(created, 0, skipped, errors);
    }

    public async Task<(QaItemDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var entity = await qa.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy hỏi đáp");
        return (await MapOneAsync(entity), null);
    }

    public async Task<(QaItemDto? Result, string? Error)> CreateAsync(CreateQaItemDto dto)
    {
        var (fields, error) = await ValidateAsync(dto.AskerId, dto.ResponderId, dto.Question,
            dto.Answer, dto.Category, dto.Status, dto.SortOrder, dto.Tags, dto.Note);
        if (error is not null) return (null, error);

        var now = DateTime.UtcNow;
        var entity = new QaItem
        {
            Id = Guid.NewGuid(),
            AskerId = dto.AskerId,
            ResponderId = dto.ResponderId,
            Question = fields.Question,
            Answer = fields.Answer,
            Category = fields.Category,
            Status = fields.Status,
            SortOrder = fields.SortOrder,
            IsFeatured = dto.IsFeatured,
            IsPublic = dto.IsPublic,
            Tags = fields.Tags,
            Note = fields.Note,
            CreatedAt = now,
            AnsweredAt = fields.AnsweredAt,
        };
        await qa.AddAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(QaItemDto? Result, string? Error)> UpdateAsync(Guid id, UpdateQaItemDto dto)
    {
        var entity = await qa.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy hỏi đáp");

        var (fields, error) = await ValidateAsync(dto.AskerId, dto.ResponderId, dto.Question,
            dto.Answer, dto.Category, dto.Status, dto.SortOrder, dto.Tags, dto.Note);
        if (error is not null) return (null, error);

        entity.AskerId = dto.AskerId;
        entity.ResponderId = dto.ResponderId;
        entity.Question = fields.Question;
        entity.Answer = fields.Answer;
        entity.Category = fields.Category;
        entity.Status = fields.Status;
        entity.SortOrder = fields.SortOrder;
        entity.IsFeatured = dto.IsFeatured;
        entity.IsPublic = dto.IsPublic;
        entity.Tags = fields.Tags;
        entity.Note = fields.Note;
        entity.AnsweredAt = fields.AnsweredAt ?? entity.AnsweredAt;
        entity.UpdatedAt = DateTime.UtcNow;
        await qa.UpdateAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id) =>
        await qa.DeleteAsync(id) ? (true, null) : (false, "Không tìm thấy hỏi đáp");

    private async Task<(QaFields Fields, string? Error)> ValidateAsync(
        Guid askerId, Guid? responderId, string question, string? answer,
        byte category, byte status, int? sortOrder, string? tags, string? note)
    {
        if (askerId == Guid.Empty) return (default, "Người hỏi không hợp lệ");
        if (await users.GetByIdAsync(askerId) is null)
            return (default, "Không tìm thấy người hỏi (AskerId)");
        if (responderId is Guid rid)
        {
            if (rid == Guid.Empty) return (default, "Người trả lời không hợp lệ");
            if (await users.GetByIdAsync(rid) is null)
                return (default, "Không tìm thấy người trả lời (ResponderId)");
        }

        var questionValue = (question ?? "").Trim();
        if (questionValue.Length is 0 or > 1000)
            return (default, "Câu hỏi không hợp lệ (1–1000 ký tự)");

        var answerValue = Trim(answer, 8000, out var answerOk);
        if (!answerOk) return (default, "Câu trả lời tối đa 8000 ký tự");

        if (!QaLabels.IsValidCategory(category))
            return (default, "Chủ đề không hợp lệ (1–5)");
        if (!QaLabels.IsValidStatus(status))
            return (default, "Trạng thái không hợp lệ (1–4)");

        var statusEnum = (QaStatus)status;
        if (statusEnum is QaStatus.Answered or QaStatus.Published
            && string.IsNullOrWhiteSpace(answerValue))
            return (default, "Trạng thái đã trả lời/công bố cần có câu trả lời");

        var order = sortOrder ?? 0;
        if (order is < 0 or > 999999)
            return (default, "Thứ tự hiển thị không hợp lệ");

        var tagsValue = Trim(tags, 300, out var tagsOk);
        if (!tagsOk) return (default, "Tags tối đa 300 ký tự");
        var noteValue = Trim(note, 500, out var noteOk);
        if (!noteOk) return (default, "Ghi chú tối đa 500 ký tự");

        DateTime? answeredAt = null;
        if (!string.IsNullOrWhiteSpace(answerValue)
            && statusEnum is QaStatus.Answered or QaStatus.Published)
            answeredAt = DateTime.UtcNow;

        return (new QaFields(
            questionValue, answerValue, (QaCategory)category, statusEnum,
            order, tagsValue, noteValue, answeredAt), null);
    }

    private async Task<List<QaItemDto>> MapListAsync(List<QaItem> list)
    {
        var names = await users.GetNameMapAsync();
        return list.Select(x => ToDto(
            x,
            names.GetValueOrDefault(x.AskerId),
            x.ResponderId is Guid rid ? names.GetValueOrDefault(rid) : null)).ToList();
    }

    private async Task<QaItemDto> MapOneAsync(QaItem x)
    {
        var asker = await users.GetByIdAsync(x.AskerId);
        string? responderName = null;
        if (x.ResponderId is Guid rid)
            responderName = (await users.GetByIdAsync(rid))?.FullName;
        return ToDto(x, asker?.FullName, responderName);
    }

    private static QaItemDto ToDto(QaItem x, string? askerName, string? responderName) =>
        new(
            x.Id, x.AskerId, askerName, x.ResponderId, responderName,
            x.Question, x.Answer, (byte)x.Category, QaLabels.CategoryOf(x.Category),
            (byte)x.Status, QaLabels.StatusOf(x.Status), x.SortOrder,
            x.IsFeatured, x.IsPublic, x.Tags, x.Note,
            x.CreatedAt, x.AnsweredAt, x.UpdatedAt);

    private static string? Trim(string? value, int maxLength, out bool valid)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        valid = trimmed is null || trimmed.Length <= maxLength;
        return trimmed;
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

    private readonly record struct QaFields(
        string Question,
        string? Answer,
        QaCategory Category,
        QaStatus Status,
        int SortOrder,
        string? Tags,
        string? Note,
        DateTime? AnsweredAt);
}
