using AuthService.Dto;
using AuthService.Entities;
using AuthService.Messaging;
using AuthService.Repositories;
using Shared.Auth;

namespace AuthService.Services;

public interface IAuthAppService
{
    Task<(LoginResponseDto? Result, string? Error)> LoginAsync(LoginRequestDto dto);
    Task<(RefreshTokenResponseDto? Result, string? Error)> RefreshAsync(RefreshTokenRequestDto dto);
    Task<(UserProfileDto? Result, string? Error)> GetCurrentUserAsync(Guid userId);
    Task<(UserProfileDto? Result, string? Error)> ChangePasswordAsync(Guid userId, ChangePasswordRequestDto dto);
    Task<(bool Success, string? Error)> LogoutAsync(Guid userId, Guid? tokenId, string? accessToken);
    Task<(int Revoked, string? Error)> LogoutAllAsync(Guid userId, Guid? exceptTokenId);
    Task<(bool Success, string? Error)> RevokeSessionAsync(Guid userId, Guid sessionId, bool isAdmin);
    Task<(List<AuthSessionDto>? Result, string? Error)> GetSessionsAsync(Guid userId, Guid? currentTokenId, Guid? forUserId, bool isAdmin);
}

public class AuthAppService : IAuthAppService
{
    private readonly IUsersApiClient _users;
    private readonly IJwtTokenService _jwt;
    private readonly IAuthTokenRepository _tokens;
    private readonly IJwtRevocationStore _revocation;
    private readonly JwtSettings _jwtSettings;

    public AuthAppService(
        IUsersApiClient users,
        IJwtTokenService jwt,
        IAuthTokenRepository tokens,
        IJwtRevocationStore revocation,
        IConfiguration configuration)
    {
        _users = users;
        _jwt = jwt;
        _tokens = tokens;
        _revocation = revocation;
        _jwtSettings = JwtSettings.From(configuration);
    }

    public async Task<(LoginResponseDto? Result, string? Error)> LoginAsync(LoginRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
            return (null, "Tên đăng nhập và mật khẩu không được để trống");

        var (user, verifyError) = await _users.VerifyCredentialsAsync(dto.Username.Trim(), dto.Password);
        if (verifyError is not null)
            return (null, verifyError);
        if (user is null)
            return (null, "Tên đăng nhập hoặc mật khẩu không đúng");

        var session = await IssueSessionAsync(user);
        return (new LoginResponseDto(
            session.AccessToken,
            session.RefreshToken,
            session.Id,
            session.AccessExpiresAt,
            session.ExpiredAt,
            ToProfile(user)), null);
    }

    public async Task<(RefreshTokenResponseDto? Result, string? Error)> RefreshAsync(RefreshTokenRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RefreshToken))
            return (null, "Refresh token không được để trống");

        var existing = await _tokens.GetByRefreshTokenAsync(dto.RefreshToken.Trim());
        if (existing is null)
            return (null, "Refresh token không hợp lệ");

        if (existing.RevokedAt is not null)
            return (null, "Refresh token đã bị thu hồi");

        if (existing.ExpiredAt <= DateTime.UtcNow)
            return (null, "Refresh token đã hết hạn");

        var user = await _users.GetByIdAsync(existing.UserId);
        if (user is null || !user.IsActive)
            return (null, "Tài khoản không còn hiệu lực");

        await RevokeTokenInternalAsync(existing);

        var session = await IssueSessionAsync(user);
        return (new RefreshTokenResponseDto(
            session.AccessToken,
            session.RefreshToken,
            session.Id,
            session.AccessExpiresAt,
            session.ExpiredAt), null);
    }

    public async Task<(UserProfileDto? Result, string? Error)> GetCurrentUserAsync(Guid userId)
    {
        var user = await _users.GetByIdAsync(userId);
        return user is null ? (null, "Không tìm thấy tài khoản") : (ToProfile(user), null);
    }

    public async Task<(UserProfileDto? Result, string? Error)> ChangePasswordAsync(Guid userId, ChangePasswordRequestDto dto)
    {
        var user = await _users.ChangePasswordAsync(userId, dto.CurrentPassword, dto.NewPassword);
        if (user is null) return (null, "Mật khẩu hiện tại không đúng hoặc không thể đổi mật khẩu");

        await LogoutAllAsync(userId, exceptTokenId: null);
        return (ToProfile(user), null);
    }

    public async Task<(bool Success, string? Error)> LogoutAsync(Guid userId, Guid? tokenId, string? accessToken)
    {
        AuthToken? token = null;
        if (tokenId.HasValue)
            token = await _tokens.GetByIdAsync(tokenId.Value);
        if (token is null && !string.IsNullOrWhiteSpace(accessToken))
            token = await _tokens.GetByAccessTokenAsync(accessToken);

        if (token is null)
            return (true, null);

        if (token.UserId != userId)
            return (false, "Không thể đăng xuất phiên của người khác");

        await RevokeTokenInternalAsync(token);
        return (true, null);
    }

    public async Task<(int Revoked, string? Error)> LogoutAllAsync(Guid userId, Guid? exceptTokenId)
    {
        var active = await _tokens.GetByUserIdAsync(userId, activeOnly: true);
        var toRevoke = active
            .Where(t => !exceptTokenId.HasValue || t.Id != exceptTokenId)
            .ToList();

        var count = await _tokens.RevokeAllForUserAsync(userId, exceptTokenId);
        var accessWindow = TimeSpan.FromMinutes(Math.Max(_jwtSettings.ExpiryMinutes, 1));

        foreach (var t in toRevoke)
        {
            var refreshRemaining = t.ExpiredAt - DateTime.UtcNow;
            var ttl = refreshRemaining > accessWindow ? refreshRemaining : accessWindow;
            await _revocation.RevokeAsync(t.Id.ToString(), ttl);
        }

        return (count, null);
    }

    public async Task<(bool Success, string? Error)> RevokeSessionAsync(Guid userId, Guid sessionId, bool isAdmin)
    {
        var token = await _tokens.GetByIdAsync(sessionId);
        if (token is null)
            return (false, "Không tìm thấy phiên đăng nhập");

        if (!isAdmin && token.UserId != userId)
            return (false, "Không có quyền thu hồi phiên này");

        await RevokeTokenInternalAsync(token);
        return (true, null);
    }

    public async Task<(List<AuthSessionDto>? Result, string? Error)> GetSessionsAsync(
        Guid userId, Guid? currentTokenId, Guid? forUserId, bool isAdmin)
    {
        var targetUserId = forUserId ?? userId;
        if (!isAdmin && targetUserId != userId)
            return (null, "Không có quyền xem phiên của người khác");

        var tokens = await _tokens.GetByUserIdAsync(targetUserId, activeOnly: false);
        var list = tokens.Select(t => new AuthSessionDto(
            t.Id,
            t.UserId,
            t.CreatedAt,
            t.ExpiredAt,
            t.RevokedAt,
            currentTokenId.HasValue && t.Id == currentTokenId,
            t.RevokedAt is null && t.ExpiredAt > DateTime.UtcNow)).ToList();

        return (list, null);
    }

    private async Task<(Guid Id, string AccessToken, string RefreshToken, DateTime AccessExpiresAt, DateTime ExpiredAt)> IssueSessionAsync(
        ExternalUserDto user)
    {
        var tokenId = Guid.NewGuid();
        var (accessToken, accessExpiresAt) = _jwt.CreateAccessToken(user, tokenId);
        var refreshToken = _jwt.CreateRefreshToken();
        var refreshExpiresAt = _jwt.GetRefreshExpiry();

        await _tokens.AddAsync(new AuthToken
        {
            Id = tokenId,
            UserId = user.Id,
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiredAt = refreshExpiresAt,
            CreatedAt = DateTime.UtcNow,
        });

        return (tokenId, accessToken, refreshToken, accessExpiresAt, refreshExpiresAt);
    }

    private async Task RevokeTokenInternalAsync(AuthToken token)
    {
        if (token.RevokedAt is not null) return;

        await _tokens.RevokeAsync(token);

        var refreshRemaining = token.ExpiredAt - DateTime.UtcNow;
        var accessWindow = TimeSpan.FromMinutes(Math.Max(_jwtSettings.ExpiryMinutes, 1));
        var ttl = refreshRemaining > accessWindow ? refreshRemaining : accessWindow;
        await _revocation.RevokeAsync(token.Id.ToString(), ttl);
    }

    private static UserProfileDto ToProfile(ExternalUserDto user) =>
        new(user.Id, user.Username, user.Email, user.FullName, user.Role, user.RoleId,
            user.Status, user.IsLocked, user.FailedLoginCount,
            user.LastLoginAt, user.LastPasswordChangedAt,
            user.CreatedAt, user.UpdatedAt,
            user.StudentId, user.StudentCode, user.StudentName,
            user.PositionIds ?? [],
            (user.Positions ?? []).Select(p => new UserPositionDto(p.Id, p.Code, p.Name, p.IsManagement)).ToList(),
            user.PermissionCodes ?? []);
}
