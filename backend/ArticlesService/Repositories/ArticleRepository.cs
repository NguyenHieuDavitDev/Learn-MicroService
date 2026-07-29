using ArticlesService.Data;
using ArticlesService.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Search;

namespace ArticlesService.Repositories;

public class ArticleRepository(ArticlesDbContext db) : IArticleRepository
{
    public Task<List<Article>> GetAllAsync(
        Guid? authorId = null, byte? category = null, byte? status = null) =>
        ApplyFilters(db.Articles.AsNoTracking(), authorId, category, status)
            .OrderByDescending(x => x.PublishedAt ?? x.CreatedAt)
            .ThenBy(x => x.Title)
            .ToListAsync();

    public async Task<(IReadOnlyList<Article> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? authorId = null,
        byte? category = null, byte? status = null, bool? isFeatured = null)
    {
        var query = ApplySearch(
                ApplyFilters(db.Articles.AsNoTracking(), authorId, category, status, isFeatured), q)
            .OrderByDescending(x => x.PublishedAt ?? x.CreatedAt)
            .ThenBy(x => x.Title);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Article>> SearchAllAsync(
        string? q, Guid? authorId = null, byte? category = null,
        byte? status = null, bool? isFeatured = null) =>
        await ApplySearch(
                ApplyFilters(db.Articles.AsNoTracking(), authorId, category, status, isFeatured), q)
            .OrderByDescending(x => x.PublishedAt ?? x.CreatedAt)
            .ThenBy(x => x.Title)
            .ToListAsync();

    public Task<Article?> GetByIdAsync(Guid id) =>
        db.Articles.FirstOrDefaultAsync(x => x.Id == id);

    public Task<Article?> GetBySlugAsync(string slug) =>
        db.Articles.FirstOrDefaultAsync(x => x.Slug == slug);

    public Task<bool> SlugExistsAsync(string slug, Guid? excludeId = null) =>
        db.Articles.AnyAsync(x =>
            x.Slug == slug && (!excludeId.HasValue || x.Id != excludeId));

    public async Task<Article> AddAsync(Article entity)
    {
        db.Articles.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(Article entity)
    {
        db.Articles.Update(entity);
        await db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await db.Articles.FindAsync(id);
        if (entity is null) return false;
        db.Articles.Remove(entity);
        await db.SaveChangesAsync();
        return true;
    }

    private static IQueryable<Article> ApplyFilters(
        IQueryable<Article> query, Guid? authorId, byte? category, byte? status,
        bool? isFeatured = null)
    {
        if (authorId.HasValue)
            query = query.Where(x => x.AuthorId == authorId.Value);
        if (category.HasValue)
            query = query.Where(x => (byte)x.Category == category.Value);
        if (status.HasValue)
            query = query.Where(x => (byte)x.Status == status.Value);
        if (isFeatured.HasValue)
            query = query.Where(x => x.IsFeatured == isFeatured.Value);
        return query;
    }

    private static IQueryable<Article> ApplySearch(IQueryable<Article> query, string? q) =>
        query.WhereApproximate(q,
            x => x.Title,
            x => x.Slug,
            x => x.Summary,
            x => x.Tags);
}
