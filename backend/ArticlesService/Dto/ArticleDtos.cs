using ArticlesService.Entities;

namespace ArticlesService.Dto;

public record ArticleDto(
    Guid Id,
    Guid AuthorId,
    string? AuthorFullName,
    string Title,
    string Slug,
    string? Summary,
    string Content,
    byte Category,
    string CategoryLabel,
    byte Status,
    string StatusLabel,
    string? CoverImageUrl,
    string? Tags,
    bool IsFeatured,
    DateTime? PublishedAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record CreateArticleDto(
    Guid AuthorId,
    string Title,
    string? Slug,
    string? Summary,
    string Content,
    byte Category,
    byte Status,
    string? CoverImageUrl,
    string? Tags,
    bool IsFeatured,
    DateTime? PublishedAt);

public record UpdateArticleDto(
    Guid AuthorId,
    string Title,
    string? Slug,
    string? Summary,
    string Content,
    byte Category,
    byte Status,
    string? CoverImageUrl,
    string? Tags,
    bool IsFeatured,
    DateTime? PublishedAt);

public static class ArticleLabels
{
    public static string CategoryOf(ArticleCategory category) => category switch
    {
        ArticleCategory.News => "Tin tức",
        ArticleCategory.Announcement => "Thông báo",
        ArticleCategory.Guide => "Hướng dẫn",
        ArticleCategory.Blog => "Blog",
        ArticleCategory.Other => "Khác",
        _ => "Không xác định",
    };

    public static string StatusOf(ArticleStatus status) => status switch
    {
        ArticleStatus.Draft => "Nháp",
        ArticleStatus.Published => "Đã xuất bản",
        ArticleStatus.Archived => "Lưu trữ",
        _ => "Không xác định",
    };

    public static bool IsValidCategory(byte value) =>
        Enum.IsDefined(typeof(ArticleCategory), value);

    public static bool IsValidStatus(byte value) =>
        Enum.IsDefined(typeof(ArticleStatus), value);
}
