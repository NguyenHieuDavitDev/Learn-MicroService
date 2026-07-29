using Microsoft.EntityFrameworkCore;
using ExperiencesService.Data;
using ExperiencesService.Entities;
using Shared.Search;

namespace ExperiencesService.Repositories;

public class ExperienceRepository : IExperienceRepository
{
    private readonly ExperiencesDbContext _db;

    public ExperienceRepository(ExperiencesDbContext db) => _db = db;

    public Task<List<Experience>> GetAllAsync(Guid? staffId = null, bool? currentOnly = null) =>
        ApplyFilters(_db.Experiences.AsNoTracking(), staffId, currentOnly)
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.Workplace)
            .ToListAsync();

    public async Task<(IReadOnlyList<Experience> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? staffId = null, bool? currentOnly = null)
    {
        var query = ApplySearch(ApplyFilters(_db.Experiences.AsNoTracking(), staffId, currentOnly), q)
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.Workplace);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Experience>> SearchAllAsync(
        string? q, Guid? staffId = null, bool? currentOnly = null) =>
        await ApplySearch(ApplyFilters(_db.Experiences.AsNoTracking(), staffId, currentOnly), q)
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.Workplace)
            .ToListAsync();

    public Task<Experience?> GetByStaffWorkplaceStartDateAsync(Guid staffId, string workplace, DateOnly startDate) =>
        _db.Experiences.FirstOrDefaultAsync(x =>
            x.StaffId == staffId
            && x.Workplace == workplace
            && x.StartDate == startDate);

    public Task<Experience?> GetByIdAsync(Guid id) =>
        _db.Experiences.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<Experience> AddAsync(Experience entity)
    {
        _db.Experiences.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(Experience entity)
    {
        _db.Experiences.Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _db.Experiences.FindAsync(id);
        if (entity is null) return false;
        _db.Experiences.Remove(entity);
        await _db.SaveChangesAsync();
        return true;
    }

    private static IQueryable<Experience> ApplyFilters(
        IQueryable<Experience> query, Guid? staffId, bool? currentOnly)
    {
        if (staffId.HasValue)
            query = query.Where(x => x.StaffId == staffId.Value);
        if (currentOnly == true)
            query = query.Where(x => x.EndDate == null);
        return query;
    }

    private static IQueryable<Experience> ApplySearch(IQueryable<Experience> query, string? q) =>
        query.WhereApproximate(q, x => x.Workplace, x => x.Position, x => x.Description);
}
