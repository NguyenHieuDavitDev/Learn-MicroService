using Microsoft.EntityFrameworkCore;
using ResearchWorksService.Data;
using ResearchWorksService.Entities;
using Shared.Search;

namespace ResearchWorksService.Repositories;

public class ResearchWorkRepository : IResearchWorkRepository
{
    private readonly ResearchWorksDbContext _db;

    public ResearchWorkRepository(ResearchWorksDbContext db) => _db = db;

    public Task<List<ResearchWork>> GetAllAsync(Guid? staffId = null, byte? researchType = null) =>
        ApplyFilters(_db.ResearchWorks.AsNoTracking(), staffId, researchType)
            .OrderByDescending(x => x.PublishedDate)
            .ThenByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Title)
            .ToListAsync();

    public async Task<(IReadOnlyList<ResearchWork> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? staffId = null, byte? researchType = null)
    {
        var query = ApplySearch(ApplyFilters(_db.ResearchWorks.AsNoTracking(), staffId, researchType), q)
            .OrderByDescending(x => x.PublishedDate)
            .ThenByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Title);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<ResearchWork>> SearchAllAsync(
        string? q, Guid? staffId = null, byte? researchType = null) =>
        await ApplySearch(ApplyFilters(_db.ResearchWorks.AsNoTracking(), staffId, researchType), q)
            .OrderByDescending(x => x.PublishedDate)
            .ThenByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Title)
            .ToListAsync();

    public Task<ResearchWork?> GetByStaffTitleYearAsync(Guid staffId, string title, int? year) =>
        _db.ResearchWorks.FirstOrDefaultAsync(x =>
            x.StaffId == staffId
            && x.Title == title
            && (year == null
                ? x.PublishedDate == null
                : x.PublishedDate != null && x.PublishedDate.Value.Year == year));

    public Task<ResearchWork?> GetByIdAsync(Guid id) =>
        _db.ResearchWorks.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<ResearchWork> AddAsync(ResearchWork entity)
    {
        _db.ResearchWorks.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(ResearchWork entity)
    {
        _db.ResearchWorks.Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _db.ResearchWorks.FindAsync(id);
        if (entity is null) return false;
        _db.ResearchWorks.Remove(entity);
        await _db.SaveChangesAsync();
        return true;
    }

    private static IQueryable<ResearchWork> ApplyFilters(
        IQueryable<ResearchWork> query, Guid? staffId, byte? researchType)
    {
        if (staffId.HasValue)
            query = query.Where(x => x.StaffId == staffId.Value);
        if (researchType.HasValue)
            query = query.Where(x => (byte)x.ResearchType == researchType.Value);
        return query;
    }

    private static IQueryable<ResearchWork> ApplySearch(IQueryable<ResearchWork> query, string? q) =>
        query.WhereApproximate(q,
            x => x.Title,
            x => x.Role,
            x => x.Organization,
            x => x.Description);
}
