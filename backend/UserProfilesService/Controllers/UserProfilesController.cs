using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserProfilesService.Dto;
using UserProfilesService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace UserProfilesService.Controllers;

[ApiController]
[Route("api/userprofiles")]
[Authorize]
public class UserProfilesController : ControllerBase
{
    private readonly IUserProfileAppService _profiles;

    public UserProfilesController(IUserProfileAppService profiles) => _profiles = profiles;

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetAll() =>
        Ok(await _profiles.GetAllAsync());

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<PagedResultDto<UserProfileDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null) =>
        Ok(await _profiles.GetPagedAsync(new PagedQuery { Page = page, PageSize = pageSize, Q = q }));

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export([FromQuery] string format = "xlsx", [FromQuery] string? q = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _profiles.ExportAsync(q, tabular);
            return TabularFileResult.File(bytes, tabular, "user-profiles");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("import-template")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> ImportTemplate([FromQuery] string format = "xlsx")
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _profiles.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "user-profiles-template");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("import")]
    [Authorize(Roles = AppRoles.Admin)]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<ImportResult>> Import(IFormFile file, [FromQuery] string? format = null)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Chưa chọn file import" });

        try
        {
            var tabular = ResolveFormat(file.FileName, format);
            await using var stream = file.OpenReadStream();
            var result = await _profiles.ImportAsync(stream, tabular);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (result, error) = await _profiles.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        return Ok(result);
    }

    [HttpGet("by-user/{userId:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetByUserId(Guid userId)
    {
        var currentUserId = GetUserId();
        if (currentUserId is null) return Unauthorized();
        if (!User.IsInRole(AppRoles.Admin) && currentUserId != userId)
            return Forbid();

        var (result, error) = await _profiles.GetByUserIdAsync(userId);
        if (error is not null) return NotFound(new { message = error });
        return Ok(result);
    }

    [HttpGet("me")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetMine()
    {
        var currentUserId = GetUserId();
        if (currentUserId is null) return Unauthorized();

        var (result, error) = await _profiles.GetByUserIdAsync(currentUserId.Value);
        if (error is not null) return NotFound(new { message = error });
        return Ok(result);
    }

    [HttpPut("by-user/{userId:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> UpsertByUserId(Guid userId, [FromBody] UpsertUserProfileDto dto)
    {
        var currentUserId = GetUserId();
        if (currentUserId is null) return Unauthorized();
        if (!User.IsInRole(AppRoles.Admin) && currentUserId != userId)
            return Forbid();

        var (result, error) = await _profiles.UpsertByUserIdAsync(userId, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpPut("me")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> UpsertMine([FromBody] UpsertUserProfileDto dto)
    {
        var currentUserId = GetUserId();
        if (currentUserId is null) return Unauthorized();

        var (result, error) = await _profiles.UpsertByUserIdAsync(currentUserId.Value, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpPost("me/avatar")]
    [Authorize(Roles = AppRoles.All)]
    [RequestSizeLimit(AvatarStorageService.MaxBytes + 64 * 1024)]
    public Task<IActionResult> UploadMyAvatar(IFormFile file) =>
        UploadAvatarInternalAsync(GetUserId(), file, requireSelfOrAdmin: true);

    [HttpPost("by-user/{userId:guid}/avatar")]
    [Authorize(Roles = AppRoles.All)]
    [RequestSizeLimit(AvatarStorageService.MaxBytes + 64 * 1024)]
    public Task<IActionResult> UploadAvatar(Guid userId, IFormFile file) =>
        UploadAvatarInternalAsync(userId, file, requireSelfOrAdmin: true);

    [HttpDelete("me/avatar")]
    [Authorize(Roles = AppRoles.All)]
    public Task<IActionResult> RemoveMyAvatar() =>
        RemoveAvatarInternalAsync(GetUserId());

    [HttpDelete("by-user/{userId:guid}/avatar")]
    [Authorize(Roles = AppRoles.All)]
    public Task<IActionResult> RemoveAvatar(Guid userId) =>
        RemoveAvatarInternalAsync(userId);

    [HttpPut("by-user/{userId:guid}/cv-layout")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> UpdateCv(Guid userId, [FromBody] UpdateCvDto dto)
    {
        var currentUserId = GetUserId();
        if (currentUserId is null) return Unauthorized();
        if (!User.IsInRole(AppRoles.Admin) && currentUserId != userId)
            return Forbid();

        var (result, error) = await _profiles.UpdateCvAsync(userId, dto.CvLayoutJson, dto.CvContentJson);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    /// <summary>Internal: UsersService gọi khi tạo/seed tài khoản.</summary>
    [HttpPost("ensure")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Ensure([FromBody] EnsureProfileDto dto)
    {
        await _profiles.EnsureProfileAsync(dto.UserId, dto.FullName, dto.Email);
        return Ok(new { message = "ok" });
    }

    /// <summary>Internal: UsersService đồng bộ FullName/Email sang hồ sơ (không gọi ngược Users).</summary>
    [HttpPost("sync-basic")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> SyncBasic([FromBody] SyncBasicProfileDto dto)
    {
        await _profiles.SyncBasicAsync(dto.UserId, dto.FullName, dto.Email);
        return Ok(new { message = "ok" });
    }

    private async Task<IActionResult> UploadAvatarInternalAsync(Guid? targetUserId, IFormFile? file, bool requireSelfOrAdmin)
    {
        var currentUserId = GetUserId();
        if (currentUserId is null) return Unauthorized();
        if (targetUserId is null) return Unauthorized();
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Chưa chọn file ảnh" });
        if (requireSelfOrAdmin && !User.IsInRole(AppRoles.Admin) && currentUserId != targetUserId)
            return Forbid();

        var (result, error) = await _profiles.UploadAvatarAsync(targetUserId.Value, file);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    private async Task<IActionResult> RemoveAvatarInternalAsync(Guid? targetUserId)
    {
        var currentUserId = GetUserId();
        if (currentUserId is null) return Unauthorized();
        if (targetUserId is null) return Unauthorized();
        if (!User.IsInRole(AppRoles.Admin) && currentUserId != targetUserId)
            return Forbid();

        var (result, error) = await _profiles.RemoveAvatarAsync(targetUserId.Value);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    private Guid? GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }

    private static TabularFormat ResolveFormat(string fileName, string? format)
    {
        if (!string.IsNullOrWhiteSpace(format))
            return TabularFormatParser.Parse(format);

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".csv" => TabularFormat.Csv,
            ".xlsx" => TabularFormat.Xlsx,
            _ => throw new ArgumentException("File phải là .csv hoặc .xlsx"),
        };
    }
}
