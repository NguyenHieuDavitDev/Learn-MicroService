using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AuthService.Dto;
using AuthService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Auth;

namespace AuthService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthAppService _auth;

    public AuthController(IAuthAppService auth) => _auth = auth;

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        var (result, error) = await _auth.LoginAsync(dto);
        if (error is not null) return Unauthorized(new { message = error });
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto dto)
    {
        var (result, error) = await _auth.RefreshAsync(dto);
        if (error is not null) return Unauthorized(new { message = error });
        return Ok(result);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var (result, error) = await _auth.GetCurrentUserAsync(userId.Value);
        if (error is not null) return NotFound(new { message = error });
        return Ok(result);
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto dto)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var (result, error) = await _auth.ChangePasswordAsync(userId.Value, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    /// <summary>Đăng xuất thiết bị hiện tại — thu hồi AuthToken.</summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var (success, error) = await _auth.LogoutAsync(userId.Value, GetTokenId(), GetBearerToken());
        if (!success) return BadRequest(new { message = error });
        return Ok(new { message = "Đã đăng xuất" });
    }

    /// <summary>Đăng xuất tất cả thiết bị (có thể giữ phiên hiện tại).</summary>
    [Authorize]
    [HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAll([FromQuery] bool keepCurrent = false)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var except = keepCurrent ? GetTokenId() : null;
        var (revoked, error) = await _auth.LogoutAllAsync(userId.Value, except);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(new { revoked, message = $"Đã thu hồi {revoked} phiên" });
    }

    /// <summary>Danh sách phiên đăng nhập (AuthTokens) của user hiện tại hoặc userId (admin).</summary>
    [Authorize]
    [HttpGet("sessions")]
    public async Task<IActionResult> GetSessions([FromQuery] Guid? userId = null)
    {
        var currentUserId = GetUserId();
        if (currentUserId is null) return Unauthorized();

        var (result, error) = await _auth.GetSessionsAsync(
            currentUserId.Value, GetTokenId(), userId, User.IsInRole(AppRoles.Admin));
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    /// <summary>Thu hồi một phiên (revoke token).</summary>
    [Authorize]
    [HttpPost("sessions/{sessionId:guid}/revoke")]
    public async Task<IActionResult> RevokeSession(Guid sessionId)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var (success, error) = await _auth.RevokeSessionAsync(
            userId.Value, sessionId, User.IsInRole(AppRoles.Admin));
        if (!success) return BadRequest(new { message = error });
        return Ok(new { message = "Đã thu hồi phiên" });
    }

    private Guid? GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }

    private Guid? GetTokenId()
    {
        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        return Guid.TryParse(jti, out var id) ? id : null;
    }

    private string? GetBearerToken()
    {
        var header = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return null;
        return header["Bearer ".Length..].Trim();
    }
}
