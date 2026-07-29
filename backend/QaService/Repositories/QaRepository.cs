using Microsoft.EntityFrameworkCore;
using QaService.Data;
using QaService.Entities;
using Shared.Search;

namespace QaService.Repositories;

public class QaRepository(QaDbContext db) : IQaRepository
{
    public Task<List<QaItem>> GetAllAsync(
        Guid? askerId = null, byte? category = null, byte? status = null) =>
        ApplyFilters(db.QaItems.AsNoTracking(), askerId, category, status)
            .OrderBy(x => x.SortOrder)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync();

    public async Task<(IReadOnlyList<QaItem> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? askerId = null,
        byte? category = null, byte? status = null, bool? isFeatured = null, bool? isPublic = null)
    {
        var query = ApplySearch(
                ApplyFilters(db.QaItems.AsNoTracking(), askerId, category, status, isFeatured, isPublic), q)
            .OrderBy(x => x.SortOrder)
            .ThenByDescending(x => x.CreatedAt);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<QaItem>> SearchAllAsync(
        string? q, Guid? askerId = null, byte? category = null, byte? status = null,
        bool? isFeatured = null, bool? isPublic = null) =>
        await ApplySearch(
                ApplyFilters(db.QaItems.AsNoTracking(), askerId, category, status, isFeatured, isPublic), q)
            .OrderBy(x => x.SortOrder)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync();

    public Task<QaItem?> GetByIdAsync(Guid id) =>
        db.QaItems.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<QaItem> AddAsync(QaItem entity)
    {
        db.QaItems.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(QaItem entity)
    {
        db.QaItems.Update(entity);
        await db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await db.QaItems.FindAsync(id);
        if (entity is null) return false;
        db.QaItems.Remove(entity);
        await db.SaveChangesAsync();
        return true;
    }

    private static IQueryable<QaItem> ApplyFilters(
        IQueryable<QaItem> query, Guid? askerId, byte? category, byte? status,
        bool? isFeatured = null, bool? isPublic = null)
    {
        if (askerId.HasValue) query = query.Where(x => x.AskerId == askerId.Value);
        if (category.HasValue) query = query.Where(x => (byte)x.Category == category.Value);
        if (status.HasValue) query = query.Where(x => (byte)x.Status == status.Value);
        if (isFeatured.HasValue) query = query.Where(x => x.IsFeatured == isFeatured.Value);
        if (isPublic.HasValue) query = query.Where(x => x.IsPublic == isPublic.Value);
        return query;
    }

    private static IQueryable<QaItem> ApplySearch(IQueryable<QaItem> query, string? q) =>
        query.WhereApproximate(q, x => x.Question, x => x.Answer, x => x.Tags, x => x.Note);
}
