using Microsoft.EntityFrameworkCore;
using PositionsService.Data;
using PositionsService.Entities;
using Shared.Search;

namespace PositionsService.Repositories;

public class PositionRepository : IPositionRepository
{
    private readonly PositionsDbContext _db;

    public PositionRepository(PositionsDbContext db) => _db = db;

    public async Task<(IReadOnlyList<Position> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q)
    {
        var query = ApplySearch(_db.Positions.AsNoTracking(), q)
            .OrderBy(p => p.Level)
            .ThenBy(p => p.Name);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Position>> SearchAllAsync(string? q) =>
        await ApplySearch(_db.Positions.AsNoTracking(), q)
            .OrderBy(p => p.Level)
            .ThenBy(p => p.Name)
            .ToListAsync();

    public Task<List<Position>> GetAllAsync() =>
        _db.Positions.AsNoTracking()
            .OrderBy(p => p.Level)
            .ThenBy(p => p.Name)
            .ToListAsync();

    public Task<Position?> GetByIdAsync(Guid id) =>
        _db.Positions.FirstOrDefaultAsync(p => p.Id == id);

    public Task<Position?> GetByCodeAsync(string code) =>
        _db.Positions.FirstOrDefaultAsync(p => p.Code == code);

    public Task<List<Position>> GetByIdsAsync(IEnumerable<Guid> ids)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0) return Task.FromResult(new List<Position>());
        return _db.Positions.AsNoTracking()
            .Where(p => list.Contains(p.Id))
            .OrderBy(p => p.Level)
            .ThenBy(p => p.Name)
            .ToListAsync();
    }

    public Task<List<Position>> GetByCodesAsync(IEnumerable<string> codes)
    {
        var list = codes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();
        if (list.Count == 0) return Task.FromResult(new List<Position>());
        return _db.Positions.AsNoTracking()
            .Where(p => list.Contains(p.Code))
            .OrderBy(p => p.Level)
            .ThenBy(p => p.Name)
            .ToListAsync();
    }

    public Task<bool> CodeExistsAsync(string code, Guid? excludeId = null) =>
        _db.Positions.AnyAsync(p => p.Code == code && (!excludeId.HasValue || p.Id != excludeId));

    public async Task<Position> AddAsync(Position position)
    {
        _db.Positions.Add(position);
        await _db.SaveChangesAsync();
        return position;
    }

    public async Task UpdateAsync(Position position)
    {
        _db.Positions.Update(position);
        await _db.SaveChangesAsync();
    }

    public async Task SetPermissionsAsync(Guid positionId, IReadOnlyList<Guid> permissionIds)
    {
        var existing = await _db.PositionPermissions.Where(pp => pp.PositionId == positionId).ToListAsync();
        _db.PositionPermissions.RemoveRange(existing);

        var now = DateTime.UtcNow;
        foreach (var pid in permissionIds.Distinct())
        {
            _db.PositionPermissions.Add(new PositionPermission
            {
                PositionId = positionId,
                PermissionId = pid,
                AssignedAt = now,
            });
        }

        await _db.SaveChangesAsync();
    }

    public async Task<Dictionary<Guid, List<Guid>>> GetPermissionIdsByPositionIdsAsync(IEnumerable<Guid> positionIds)
    {
        var ids = positionIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, List<Guid>>();

        var rows = await _db.PositionPermissions.AsNoTracking()
            .Where(pp => ids.Contains(pp.PositionId))
            .Select(pp => new { pp.PositionId, pp.PermissionId })
            .ToListAsync();

        return ids.ToDictionary(
            id => id,
            id => rows.Where(r => r.PositionId == id).Select(r => r.PermissionId).ToList());
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var position = await _db.Positions.FindAsync(id);
        if (position is null) return false;
        _db.Positions.Remove(position);
        await _db.SaveChangesAsync();
        return true;
    }

    public Task<int> CountAsync() => _db.Positions.CountAsync();

    private static IQueryable<Position> ApplySearch(IQueryable<Position> query, string? q) =>
        query.WhereApproximate(q, p => p.Code, p => p.Name, p => p.Description, p => p.DefaultRoleName);
}
