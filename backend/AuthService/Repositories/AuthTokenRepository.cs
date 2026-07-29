using AuthService.Data;
using AuthService.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Repositories;

public class AuthTokenRepository : IAuthTokenRepository
{
    private readonly AuthDbContext _db;

    public AuthTokenRepository(AuthDbContext db) => _db = db;

    public Task<AuthToken?> GetByIdAsync(Guid id) =>
        _db.AuthTokens.FirstOrDefaultAsync(t => t.Id == id);

    public Task<AuthToken?> GetByRefreshTokenAsync(string refreshToken) =>
        _db.AuthTokens.FirstOrDefaultAsync(t => t.RefreshToken == refreshToken);

    public Task<AuthToken?> GetByAccessTokenAsync(string accessToken) =>
        _db.AuthTokens.FirstOrDefaultAsync(t => t.AccessToken == accessToken);

    public Task<List<AuthToken>> GetByUserIdAsync(Guid userId, bool activeOnly = false)
    {
        var q = _db.AuthTokens.AsNoTracking().Where(t => t.UserId == userId);
        if (activeOnly)
            q = q.Where(t => t.RevokedAt == null && t.ExpiredAt > DateTime.UtcNow);
        return q.OrderByDescending(t => t.CreatedAt).ToListAsync();
    }

    public async Task<AuthToken> AddAsync(AuthToken token)
    {
        _db.AuthTokens.Add(token);
        await _db.SaveChangesAsync();
        return token;
    }

    public async Task UpdateAsync(AuthToken token)
    {
        _db.AuthTokens.Update(token);
        await _db.SaveChangesAsync();
    }

    public async Task<int> RevokeAsync(AuthToken token)
    {
        if (token.RevokedAt is not null) return 0;
        token.RevokedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return 1;
    }

    public async Task<int> RevokeAllForUserAsync(Guid userId, Guid? exceptTokenId = null)
    {
        var now = DateTime.UtcNow;
        var tokens = await _db.AuthTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiredAt > now)
            .Where(t => !exceptTokenId.HasValue || t.Id != exceptTokenId)
            .ToListAsync();

        foreach (var t in tokens)
            t.RevokedAt = now;

        if (tokens.Count > 0)
            await _db.SaveChangesAsync();
        return tokens.Count;
    }
}
