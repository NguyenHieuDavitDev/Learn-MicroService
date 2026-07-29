using UserProfilesService.Data;
using UserProfilesService.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Search;

namespace UserProfilesService.Repositories;

public interface IUserProfileRepository
{
    Task<(IReadOnlyList<UserProfile> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q);
    Task<IReadOnlyList<UserProfile>> SearchAllAsync(string? q);
    Task<List<UserProfile>> GetAllAsync();
    Task<UserProfile?> GetByIdAsync(Guid id);
    Task<UserProfile?> GetByUserIdAsync(Guid userId);
    Task<bool> IdentityNumberExistsAsync(string identityNumber, Guid? excludeProfileId = null);
    Task<UserProfile> AddAsync(UserProfile profile);
    Task UpdateAsync(UserProfile profile);
}

public class UserProfileRepository : IUserProfileRepository
{
    private readonly UserProfilesDbContext _db;

    public UserProfileRepository(UserProfilesDbContext db) => _db = db;

    public async Task<(IReadOnlyList<UserProfile> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q)
    {
        var query = ApplySearch(_db.UserProfiles.AsNoTracking(), q).OrderBy(p => p.FullName);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<UserProfile>> SearchAllAsync(string? q) =>
        await ApplySearch(_db.UserProfiles.AsNoTracking(), q).OrderBy(p => p.FullName).ToListAsync();

    public Task<List<UserProfile>> GetAllAsync() =>
        _db.UserProfiles.AsNoTracking().OrderBy(p => p.FullName).ToListAsync();

    public Task<UserProfile?> GetByIdAsync(Guid id) =>
        _db.UserProfiles.FirstOrDefaultAsync(p => p.Id == id);

    public Task<UserProfile?> GetByUserIdAsync(Guid userId) =>
        _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

    public Task<bool> IdentityNumberExistsAsync(string identityNumber, Guid? excludeProfileId = null) =>
        _db.UserProfiles.AnyAsync(p =>
            p.IdentityNumber == identityNumber
            && (!excludeProfileId.HasValue || p.Id != excludeProfileId));

    public async Task<UserProfile> AddAsync(UserProfile profile)
    {
        _db.UserProfiles.Add(profile);
        await _db.SaveChangesAsync();
        return profile;
    }

    public async Task UpdateAsync(UserProfile profile)
    {
        profile.UpdatedAt = DateTime.UtcNow;
        _db.UserProfiles.Update(profile);
        await _db.SaveChangesAsync();
    }

    private static IQueryable<UserProfile> ApplySearch(IQueryable<UserProfile> query, string? q) =>
        query.WhereApproximate(q,
            p => p.FullName,
            p => p.Email,
            p => p.PhoneNumber,
            p => p.IdentityNumber,
            p => p.Address);
}
