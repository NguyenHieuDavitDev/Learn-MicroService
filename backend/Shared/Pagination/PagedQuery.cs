namespace Shared.Pagination;

public record PagedQuery
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? Q { get; init; }

    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public (int Page, int PageSize, string? Search) Normalize()
    {
        var page = Math.Max(1, Page);
        var size = Math.Clamp(PageSize <= 0 ? DefaultPageSize : PageSize, 1, MaxPageSize);
        var search = string.IsNullOrWhiteSpace(Q) ? null : Q.Trim();
        return (page, size, search);
    }
}

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages)
{
    public static PagedResult<T> Create(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
    {
        var totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<T>(items, page, pageSize, totalCount, Math.Max(totalPages, totalCount == 0 ? 0 : 1));
    }
}

/// <summary>API response alias — tương thích client dùng PagedResultDto.</summary>
public record PagedResultDto<T>(
    IEnumerable<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages)
{
    public static PagedResultDto<T> From(PagedResult<T> source) =>
        new(source.Items, source.Page, source.PageSize, source.TotalCount, source.TotalPages);
}
