using Microsoft.EntityFrameworkCore;
using Shared.Search;
using TypesService.Data;
using TypesService.Entities;

namespace TypesService.Repositories;

public class TypeRepository : ITypeRepository
{
    private readonly TypesDbContext _db;

    public TypeRepository(TypesDbContext db) => _db = db;

    public async Task<(IReadOnlyList<CatalogType> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q)
    {
        var query = ApplySearch(_db.Types.AsNoTracking(), q).OrderBy(t => t.Name);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<CatalogType>> SearchAllAsync(string? q) =>
        await ApplySearch(_db.Types.AsNoTracking(), q).OrderBy(t => t.Name).ToListAsync();

    public Task<List<CatalogType>> GetAllAsync() =>
        _db.Types.AsNoTracking().OrderBy(t => t.Name).ToListAsync();

    public Task<CatalogType?> GetByIdAsync(Guid id) =>
        _db.Types.FirstOrDefaultAsync(t => t.Id == id);

    public Task<CatalogType?> GetByNameAsync(string name) =>
        _db.Types.FirstOrDefaultAsync(t => t.Name == name);

    public Task<bool> NameExistsAsync(string name, Guid? excludeId = null) =>
        _db.Types.AnyAsync(t => t.Name == name && (!excludeId.HasValue || t.Id != excludeId));

    public async Task<CatalogType> AddAsync(CatalogType type)
    {
        _db.Types.Add(type);
        await _db.SaveChangesAsync();
        return type;
    }

    public async Task UpdateAsync(CatalogType type)
    {
        _db.Types.Update(type);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var type = await _db.Types.FindAsync(id);
        if (type is null) return false;
        _db.Types.Remove(type);
        await _db.SaveChangesAsync();
        return true;
    }

    public Task<int> CountAsync() => _db.Types.CountAsync();

    private static IQueryable<CatalogType> ApplySearch(IQueryable<CatalogType> query, string? q) =>
        query.WhereApproximate(q, t => t.Name, t => t.Description);
}
