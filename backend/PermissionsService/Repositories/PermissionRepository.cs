using Microsoft.EntityFrameworkCore;
using PermissionsService.Data;
using PermissionsService.Entities;
using Shared.Search;

namespace PermissionsService.Repositories;

public class PermissionRepository : IPermissionRepository
{
    private readonly PermissionsDbContext _db;

    public PermissionRepository(PermissionsDbContext db) => _db = db;

    public Task<List<Permission>> GetAllAsync() =>
        _db.Permissions.AsNoTracking().OrderBy(p => p.Code).ToListAsync();

    public async Task<(IReadOnlyList<Permission> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q)
    {
        var query = ApplySearch(_db.Permissions.AsNoTracking(), q).OrderBy(p => p.Code);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Permission>> SearchAllAsync(string? q) =>
        await ApplySearch(_db.Permissions.AsNoTracking(), q).OrderBy(p => p.Code).ToListAsync();

    public Task<Permission?> GetByIdAsync(Guid id) =>
        _db.Permissions.FirstOrDefaultAsync(p => p.Id == id);

    public Task<Permission?> GetByCodeAsync(string code) =>
        _db.Permissions.FirstOrDefaultAsync(p => p.Code == code);

    public Task<bool> CodeExistsAsync(string code, Guid? excludeId = null) =>
        _db.Permissions.AnyAsync(p => p.Code == code && (!excludeId.HasValue || p.Id != excludeId));

    public async Task<Permission> AddAsync(Permission permission)
    {
        _db.Permissions.Add(permission);
        await _db.SaveChangesAsync();
        return permission;
    }

    public async Task UpdateAsync(Permission permission)
    {
        _db.Permissions.Update(permission);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var permission = await _db.Permissions.FindAsync(id);
        if (permission is null) return false;
        _db.Permissions.Remove(permission);
        await _db.SaveChangesAsync();
        return true;
    }

    public Task<int> CountAsync() => _db.Permissions.CountAsync();

    private static IQueryable<Permission> ApplySearch(IQueryable<Permission> query, string? q) =>
        query.WhereApproximate(q, p => p.Code, p => p.Description);
}
