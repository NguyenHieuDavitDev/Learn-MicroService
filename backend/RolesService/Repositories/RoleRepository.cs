using Microsoft.EntityFrameworkCore;
using RolesService.Data;
using RolesService.Entities;
using Shared.Search;

namespace RolesService.Repositories;

public class RoleRepository : IRoleRepository
{
    private readonly RolesDbContext _db;

    public RoleRepository(RolesDbContext db) => _db = db;

    public async Task<(IReadOnlyList<AppRole> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q)
    {
        var query = ApplySearch(_db.Roles.AsNoTracking(), q).OrderBy(r => r.Name);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<AppRole>> SearchAllAsync(string? q) =>
        await ApplySearch(_db.Roles.AsNoTracking(), q).OrderBy(r => r.Name).ToListAsync();

    public Task<List<AppRole>> GetAllAsync() =>
        _db.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync();

    public Task<AppRole?> GetByIdAsync(int id) =>
        _db.Roles.FirstOrDefaultAsync(r => r.Id == id);

    public Task<AppRole?> GetByNameAsync(string name) =>
        _db.Roles.FirstOrDefaultAsync(r => r.Name == name);

    public Task<bool> NameExistsAsync(string name, int? excludeId = null) =>
        _db.Roles.AnyAsync(r => r.Name == name && (!excludeId.HasValue || r.Id != excludeId));

    public async Task<AppRole> AddAsync(AppRole role)
    {
        _db.Roles.Add(role);
        await _db.SaveChangesAsync();
        return role;
    }

    public async Task UpdateAsync(AppRole role)
    {
        _db.Roles.Update(role);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var role = await _db.Roles.FindAsync(id);
        if (role is null) return false;
        _db.Roles.Remove(role);
        await _db.SaveChangesAsync();
        return true;
    }

    public Task<int> CountAsync() => _db.Roles.CountAsync();

    public async Task<List<Guid>> GetPermissionIdsAsync(int roleId) =>
        await _db.RolePermissions.AsNoTracking()
            .Where(rp => rp.RoleId == roleId)
            .Select(rp => rp.PermissionId)
            .ToListAsync();

    public async Task<Dictionary<int, List<Guid>>> GetPermissionIdsByRoleIdsAsync(IEnumerable<int> roleIds)
    {
        var ids = roleIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<int, List<Guid>>();

        var rows = await _db.RolePermissions.AsNoTracking()
            .Where(rp => ids.Contains(rp.RoleId))
            .Select(rp => new { rp.RoleId, rp.PermissionId })
            .ToListAsync();

        return ids.ToDictionary(
            id => id,
            id => rows.Where(r => r.RoleId == id).Select(r => r.PermissionId).ToList());
    }

    public async Task SetPermissionsAsync(int roleId, IReadOnlyList<Guid> permissionIds)
    {
        var existing = await _db.RolePermissions.Where(rp => rp.RoleId == roleId).ToListAsync();
        _db.RolePermissions.RemoveRange(existing);

        var unique = permissionIds.Distinct().ToList();
        var now = DateTime.UtcNow;
        foreach (var permissionId in unique)
        {
            _db.RolePermissions.Add(new RolePermission
            {
                RoleId = roleId,
                PermissionId = permissionId,
                AssignedAt = now,
            });
        }

        await _db.SaveChangesAsync();
    }

    private static IQueryable<AppRole> ApplySearch(IQueryable<AppRole> query, string? q) =>
        query.WhereApproximate(q, r => r.Name, r => r.Description);
}
