using AuthService.Entities;

namespace AuthService.Repositories;

public interface IAuthTokenRepository
{
    Task<AuthToken?> GetByIdAsync(Guid id);
    Task<AuthToken?> GetByRefreshTokenAsync(string refreshToken);
    Task<AuthToken?> GetByAccessTokenAsync(string accessToken);
    Task<List<AuthToken>> GetByUserIdAsync(Guid userId, bool activeOnly = false);
    Task<AuthToken> AddAsync(AuthToken token);
    Task UpdateAsync(AuthToken token);
    Task<int> RevokeAsync(AuthToken token);
    Task<int> RevokeAllForUserAsync(Guid userId, Guid? exceptTokenId = null);
}
