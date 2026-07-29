using UsersService.Data;
using UsersService.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Search;

namespace UsersService.Repositories;

public class UserRepository : IUserRepository
{
    private readonly UsersDbContext _db;

    public UserRepository(UsersDbContext db) => _db = db;

    private IQueryable<AppUser> ActiveUsers =>
        _db.Users.Where(u => !u.IsDeleted);

    public async Task<(IReadOnlyList<AppUser> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q)
    {
        var query = ApplySearch(ActiveUsers.AsNoTracking(), q).OrderBy(u => u.Username);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<AppUser>> SearchAllAsync(string? q) =>
        await ApplySearch(ActiveUsers.AsNoTracking(), q).OrderBy(u => u.Username).ToListAsync();

    public Task<List<AppUser>> GetAllAsync() =>
        ActiveUsers.AsNoTracking().OrderBy(u => u.Username).ToListAsync();

    public Task<AppUser?> GetByIdAsync(Guid id) =>
        ActiveUsers.FirstOrDefaultAsync(u => u.Id == id);

    public Task<AppUser?> GetByUsernameAsync(string username) =>
        ActiveUsers.FirstOrDefaultAsync(u => u.Username == username);

    public Task<bool> UsernameExistsAsync(string username, Guid? excludeId = null) =>
        ActiveUsers.AnyAsync(u => u.Username == username && (!excludeId.HasValue || u.Id != excludeId));

    public Task<bool> EmailExistsAsync(string email, Guid? excludeId = null) =>
        ActiveUsers.AnyAsync(u => u.Email == email && (!excludeId.HasValue || u.Id != excludeId));

    public Task<bool> StudentIdLinkedAsync(int studentId, Guid? excludeUserId = null) =>
        ActiveUsers.AnyAsync(u => u.StudentId == studentId && (!excludeUserId.HasValue || u.Id != excludeUserId));

    public Task<AppUser?> GetByStudentIdAsync(int studentId) =>
        ActiveUsers.AsNoTracking().FirstOrDefaultAsync(u => u.StudentId == studentId);

    public Task<int> CountByRoleIdAsync(int roleId, bool activeOnly = true) =>
        ActiveUsers.CountAsync(u =>
            u.RoleId == roleId
            && (!activeOnly || (u.Status == UserStatuses.Active && !u.IsLocked)));

    public async Task<AppUser> AddAsync(AppUser user)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    public async Task UpdateAsync(AppUser user)
    {
        user.UpdatedAt = DateTime.UtcNow;
        _db.Users.Update(user);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> SoftDeleteAsync(Guid id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
        if (user is null) return false;
        user.IsDeleted = true;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public Task<int> CountAsync() => ActiveUsers.CountAsync();

    public Task<List<Guid>> GetPositionIdsAsync(Guid userId) =>
        _db.UserPositions.AsNoTracking()
            .Where(up => up.UserId == userId)
            .Select(up => up.PositionId)
            .ToListAsync();

    public async Task<Dictionary<Guid, List<Guid>>> GetPositionIdsByUserIdsAsync(IEnumerable<Guid> userIds)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, List<Guid>>();

        var rows = await _db.UserPositions.AsNoTracking()
            .Where(up => ids.Contains(up.UserId))
            .Select(up => new { up.UserId, up.PositionId })
            .ToListAsync();

        return ids.ToDictionary(
            id => id,
            id => rows.Where(r => r.UserId == id).Select(r => r.PositionId).ToList());
    }

    public async Task SetPositionsAsync(Guid userId, IReadOnlyList<Guid> positionIds)
    {
        var existing = await _db.UserPositions.Where(up => up.UserId == userId).ToListAsync();
        _db.UserPositions.RemoveRange(existing);

        var now = DateTime.UtcNow;
        foreach (var positionId in positionIds.Distinct())
        {
            _db.UserPositions.Add(new UserPosition
            {
                UserId = userId,
                PositionId = positionId,
                AssignedAt = now,
            });
        }

        await _db.SaveChangesAsync();
    }

    private static IQueryable<AppUser> ApplySearch(IQueryable<AppUser> query, string? q) =>
        query.WhereApproximate(q, u => u.Username, u => u.Email, u => u.FullName);
}
