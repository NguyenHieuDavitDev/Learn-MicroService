using Microsoft.EntityFrameworkCore;
using Shared.Pagination;
using Shared.Search;

namespace Shared.Pagination;

public static class QueryablePagingExtensions
{
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return PagedResult<T>.Create(items, page, pageSize, total);
    }

    public static async Task<PagedResult<TOut>> ToPagedResultAsync<T, TOut>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        Func<T, TOut> map,
        CancellationToken ct = default)
    {
        var paged = await query.ToPagedResultAsync(page, pageSize, ct);
        return PagedResult<TOut>.Create(
            paged.Items.Select(map).ToList(),
            paged.Page,
            paged.PageSize,
            paged.TotalCount);
    }
}
