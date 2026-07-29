using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ArticlesService.Dto;
using ArticlesService.Entities;
using ArticlesService.Messaging;
using ArticlesService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace ArticlesService.Services;

public interface IArticleAppService
{
    Task<List<ArticleDto>> GetAllAsync(Guid? authorId = null, byte? category = null, byte? status = null);
    Task<PagedResultDto<ArticleDto>> GetPagedAsync(
        PagedQuery query, Guid? authorId = null, byte? category = null,
        byte? status = null, bool? isFeatured = null);
    Task<byte[]> ExportAsync(
        string? q, TabularFormat format, Guid? authorId = null, byte? category = null,
        byte? status = null, bool? isFeatured = null);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<(ArticleDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(ArticleDto? Result, string? Error)> GetBySlugAsync(string slug);
    Task<(ArticleDto? Result, string? Error)> CreateAsync(CreateArticleDto dto);
    Task<(ArticleDto? Result, string? Error)> UpdateAsync(Guid id, UpdateArticleDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}

public partial class ArticleAppService(
    IArticleRepository articles,
    IUsersApiClient users) : IArticleAppService
{
    public static readonly string[] ImportHeaders =
    [
        "AuthorUsername", "Title", "Slug", "Summary", "Content", "Category",
        "Status", "CoverImageUrl", "Tags", "IsFeatured", "PublishedAt"
    ];

    public async Task<List<ArticleDto>> GetAllAsync(
        Guid? authorId = null, byte? category = null, byte? status = null)
    {
        var list = await articles.GetAllAsync(authorId, category, status);
        return await MapListAsync(list);
    }

    public async Task<PagedResultDto<ArticleDto>> GetPagedAsync(
        PagedQuery query, Guid? authorId = null, byte? category = null,
        byte? status = null, bool? isFeatured = null)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await articles.GetPagedAsync(
            page, pageSize, q, authorId, category, status, isFeatured);
        var dtos = await MapListAsync(items.ToList());
        return PagedResultDto<ArticleDto>.From(
            PagedResult<ArticleDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(
        string? q, TabularFormat format, Guid? authorId = null, byte? category = null,
        byte? status = null, bool? isFeatured = null)
    {
        var list = await articles.SearchAllAsync(q, authorId, category, status, isFeatured);
        var userList = await users.GetAllAsync();
        var userById = userList.ToDictionary(u => u.Id);
        var rows = list.Select(x =>
        {
            var username = userById.TryGetValue(x.AuthorId, out var u) ? u.Username : null;
            return (IReadOnlyList<string?>)
            [
                username,
                x.Title,
                x.Slug,
                x.Summary,
                x.Content,
                ((byte)x.Category).ToString(),
                ((byte)x.Status).ToString(),
                x.CoverImageUrl,
                x.Tags,
                x.IsFeatured ? "1" : "0",
                x.PublishedAt?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "Articles");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Articles"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Articles");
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
                if (!TabularIO.TryGetRequired(row, "AuthorUsername", out var username, out var err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "Title", out var title, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "Content", out var content, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }

                var user = await users.GetByUsernameAsync(username);
                if (user is null)
                {
                    errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy tác giả '{username}'"));
                    continue;
                }

                var slug = TabularIO.Get(row, "Slug");
                var category = ParseByte(TabularIO.Get(row, "Category"), (byte)ArticleCategory.News);
                var status = ParseByte(TabularIO.Get(row, "Status"), (byte)ArticleStatus.Draft);
                var isFeatured = ParseBool(TabularIO.Get(row, "IsFeatured"));
                DateTime? publishedAt = null;
                var publishedRaw = TabularIO.Get(row, "PublishedAt");
                if (!string.IsNullOrWhiteSpace(publishedRaw))
                {
                    if (!DateTime.TryParse(publishedRaw, CultureInfo.InvariantCulture,
                            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                            out var parsed))
                    {
                        errors.Add(new ImportRowError(rowNumber, "PublishedAt không hợp lệ"));
                        continue;
                    }
                    publishedAt = parsed;
                }

                var existing = string.IsNullOrWhiteSpace(slug)
                    ? null
                    : await articles.GetBySlugAsync(NormalizeSlug(slug) ?? slug);
                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateArticleDto(
                        user.Id, title, slug, TabularIO.Get(row, "Summary"), content,
                        category, status, TabularIO.Get(row, "CoverImageUrl"),
                        TabularIO.Get(row, "Tags"), isFeatured, publishedAt));
                    if (error is not null) { errors.Add(new ImportRowError(rowNumber, error)); continue; }
                    created++;
                    _ = result;
                }
                else
                {
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateArticleDto(
                        user.Id, title, slug, TabularIO.Get(row, "Summary"), content,
                        category, status, TabularIO.Get(row, "CoverImageUrl"),
                        TabularIO.Get(row, "Tags"), isFeatured, publishedAt));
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

    public async Task<(ArticleDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var entity = await articles.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy bài viết");
        return (await MapOneAsync(entity), null);
    }

    public async Task<(ArticleDto? Result, string? Error)> GetBySlugAsync(string slug)
    {
        var normalized = NormalizeSlug(slug);
        if (normalized is null) return (null, "Slug không hợp lệ");
        var entity = await articles.GetBySlugAsync(normalized);
        if (entity is null) return (null, "Không tìm thấy bài viết");
        return (await MapOneAsync(entity), null);
    }

    public async Task<(ArticleDto? Result, string? Error)> CreateAsync(CreateArticleDto dto)
    {
        var (fields, error) = await ValidateAsync(
            dto.AuthorId, dto.Title, dto.Slug, dto.Summary, dto.Content,
            dto.Category, dto.Status, dto.CoverImageUrl, dto.Tags, dto.PublishedAt, null);
        if (error is not null) return (null, error);

        var now = DateTime.UtcNow;
        var entity = new Article
        {
            Id = Guid.NewGuid(),
            AuthorId = dto.AuthorId,
            Title = fields.Title,
            Slug = fields.Slug,
            Summary = fields.Summary,
            Content = fields.Content,
            Category = fields.Category,
            Status = fields.Status,
            CoverImageUrl = fields.CoverImageUrl,
            Tags = fields.Tags,
            IsFeatured = dto.IsFeatured,
            PublishedAt = fields.PublishedAt,
            CreatedAt = now,
        };

        await articles.AddAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(ArticleDto? Result, string? Error)> UpdateAsync(Guid id, UpdateArticleDto dto)
    {
        var entity = await articles.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy bài viết");

        var (fields, error) = await ValidateAsync(
            dto.AuthorId, dto.Title, dto.Slug, dto.Summary, dto.Content,
            dto.Category, dto.Status, dto.CoverImageUrl, dto.Tags, dto.PublishedAt, id);
        if (error is not null) return (null, error);

        entity.AuthorId = dto.AuthorId;
        entity.Title = fields.Title;
        entity.Slug = fields.Slug;
        entity.Summary = fields.Summary;
        entity.Content = fields.Content;
        entity.Category = fields.Category;
        entity.Status = fields.Status;
        entity.CoverImageUrl = fields.CoverImageUrl;
        entity.Tags = fields.Tags;
        entity.IsFeatured = dto.IsFeatured;
        entity.PublishedAt = fields.PublishedAt;
        entity.UpdatedAt = DateTime.UtcNow;

        await articles.UpdateAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await articles.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy bài viết");
    }

    private async Task<(ArticleFields Fields, string? Error)> ValidateAsync(
        Guid authorId,
        string title,
        string? slug,
        string? summary,
        string content,
        byte category,
        byte status,
        string? coverImageUrl,
        string? tags,
        DateTime? publishedAt,
        Guid? excludeId)
    {
        if (authorId == Guid.Empty)
            return (default, "Tác giả không hợp lệ");
        if (await users.GetByIdAsync(authorId) is null)
            return (default, "Không tìm thấy tác giả (AuthorId)");

        var titleValue = (title ?? "").Trim();
        if (titleValue.Length is 0 or > 250)
            return (default, "Tiêu đề không hợp lệ (1–250 ký tự)");

        var slugValue = string.IsNullOrWhiteSpace(slug)
            ? GenerateSlug(titleValue)
            : NormalizeSlug(slug);
        if (slugValue is null || slugValue.Length is 0 or > 280)
            return (default, "Slug không hợp lệ (1–280 ký tự, a-z, 0-9, dấu gạch ngang)");
        if (await articles.SlugExistsAsync(slugValue, excludeId))
            return (default, "Slug đã tồn tại");

        var contentValue = (content ?? "").Trim();
        if (contentValue.Length is 0 or > 16000)
            return (default, "Nội dung không hợp lệ (1–16000 ký tự)");

        if (!ArticleLabels.IsValidCategory(category))
            return (default, "Loại bài viết không hợp lệ (1–5)");
        if (!ArticleLabels.IsValidStatus(status))
            return (default, "Trạng thái không hợp lệ (1–3)");

        var summaryValue = Trim(summary, 500, out var summaryOk);
        if (!summaryOk) return (default, "Tóm tắt tối đa 500 ký tự");

        var cover = Trim(coverImageUrl, 500, out var coverOk);
        if (!coverOk) return (default, "URL ảnh bìa tối đa 500 ký tự");

        var tagsValue = Trim(tags, 300, out var tagsOk);
        if (!tagsOk) return (default, "Tags tối đa 300 ký tự");

        DateTime? published = publishedAt;
        if ((ArticleStatus)status == ArticleStatus.Published)
            published ??= DateTime.UtcNow;
        else if ((ArticleStatus)status == ArticleStatus.Draft && publishedAt is null)
            published = null;

        return (new ArticleFields(
            titleValue, slugValue, summaryValue, contentValue,
            (ArticleCategory)category, (ArticleStatus)status,
            cover, tagsValue, published), null);
    }

    private async Task<List<ArticleDto>> MapListAsync(List<Article> list)
    {
        var names = await users.GetNameMapAsync();
        return list.Select(x => ToDto(x, names.GetValueOrDefault(x.AuthorId))).ToList();
    }

    private async Task<ArticleDto> MapOneAsync(Article x)
    {
        var user = await users.GetByIdAsync(x.AuthorId);
        return ToDto(x, user?.FullName);
    }

    private static ArticleDto ToDto(Article x, string? authorName) =>
        new(
            x.Id, x.AuthorId, authorName, x.Title, x.Slug, x.Summary, x.Content,
            (byte)x.Category, ArticleLabels.CategoryOf(x.Category),
            (byte)x.Status, ArticleLabels.StatusOf(x.Status),
            x.CoverImageUrl, x.Tags, x.IsFeatured, x.PublishedAt,
            x.CreatedAt, x.UpdatedAt);

    private static string? Trim(string? value, int maxLength, out bool valid)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        valid = trimmed is null || trimmed.Length <= maxLength;
        return trimmed;
    }

    private static string GenerateSlug(string title)
    {
        var normalized = title.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            var uc = CharUnicodeInfo.GetUnicodeCategory(c);
            if (uc == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            else if (char.IsWhiteSpace(c) || c is '-' or '_') sb.Append('-');
        }
        var slug = HyphenCollapseRegex().Replace(sb.ToString(), "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? $"bai-viet-{DateTime.UtcNow:yyyyMMddHHmmss}" : slug;
    }

    private static string? NormalizeSlug(string? slug)
    {
        if (string.IsNullOrWhiteSpace(slug)) return null;
        var value = slug.Trim().ToLowerInvariant().Replace(' ', '-');
        value = HyphenCollapseRegex().Replace(value, "-").Trim('-');
        return SlugRegex().IsMatch(value) ? value : null;
    }

    private static byte ParseByte(string? raw, byte fallback) =>
        byte.TryParse(raw, out var value) ? value : fallback;

    private static bool ParseBool(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var v = raw.Trim().ToLowerInvariant();
        return v is "1" or "true" or "yes" or "x" or "có" or "co";
    }

    [GeneratedRegex(@"-+")]
    private static partial Regex HyphenCollapseRegex();

    [GeneratedRegex(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex SlugRegex();

    private readonly record struct ArticleFields(
        string Title,
        string Slug,
        string? Summary,
        string Content,
        ArticleCategory Category,
        ArticleStatus Status,
        string? CoverImageUrl,
        string? Tags,
        DateTime? PublishedAt);
}
