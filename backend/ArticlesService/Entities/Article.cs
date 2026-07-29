namespace ArticlesService.Entities;

/// <summary>Loại bài viết (TINYINT).</summary>
public enum ArticleCategory : byte
{
    News = 1,
    Announcement = 2,
    Guide = 3,
    Blog = 4,
    Other = 5,
}

/// <summary>Trạng thái bài viết (TINYINT).</summary>
public enum ArticleStatus : byte
{
    Draft = 1,
    Published = 2,
    Archived = 3,
}

/// <summary>
/// Bài viết / tin tức (AuthorId → Users/UserProfiles).
/// </summary>
public class Article
{
    public Guid Id { get; set; }
    /// <summary>UserId tác giả.</summary>
    public Guid AuthorId { get; set; }
    public string Title { get; set; } = "";
    /// <summary>Slug URL (duy nhất, không dấu khoảng trắng).</summary>
    public string Slug { get; set; } = "";
    public string? Summary { get; set; }
    public string Content { get; set; } = "";
    public ArticleCategory Category { get; set; } = ArticleCategory.News;
    public ArticleStatus Status { get; set; } = ArticleStatus.Draft;
    public string? CoverImageUrl { get; set; }
    /// <summary>Tags phân tách bằng dấu phẩy.</summary>
    public string? Tags { get; set; }
    public bool IsFeatured { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
