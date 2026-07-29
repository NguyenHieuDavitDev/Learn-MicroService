using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UsersService.Dto;
using UsersService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace UsersService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserAppService _users;

    public UsersController(IUserAppService users) => _users = users;

    [HttpPost("verify")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Verify([FromBody] VerifyCredentialsDto dto)
    {
        try
        {
            var (result, error) = await _users.VerifyCredentialsAsync(dto);
            if (error is not null) return Unauthorized(new { message = error });
            return Ok(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[UsersService] Lỗi verify: {ex.Message}");
            return StatusCode(500, new { message = "Lỗi hệ thống xác thực, vui lòng thử lại" });
        }
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetAll() =>
        Ok(await _users.GetAllAsync());

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<PagedResultDto<UserDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null) =>
        Ok(await _users.GetPagedAsync(new PagedQuery { Page = page, PageSize = pageSize, Q = q }));

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export([FromQuery] string format = "xlsx", [FromQuery] string? q = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _users.ExportAsync(q, tabular);
            return TabularFileResult.File(bytes, tabular, "users");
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
            var bytes = await _users.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "users-template");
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
            var result = await _users.ImportAsync(stream, tabular);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var currentUserId = GetUserId();
        var isAdmin = User.IsInRole(AppRoles.Admin);
        if (!isAdmin && currentUserId != id)
            return Forbid();

        var (result, error) = await _users.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
    {
        var (result, error) = await _users.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserDto dto)
    {
        var (result, error) = await _users.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpPost("{id:guid}/change-password")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> ChangePassword(Guid id, [FromBody] ChangePasswordDto dto)
    {
        var currentUserId = GetUserId();
        if (currentUserId != id && !User.IsInRole(AppRoles.Admin))
            return Forbid();

        var (result, error) = await _users.ChangePasswordAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpPatch("{id:guid}/display")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> SyncDisplay(Guid id, [FromBody] SyncUserDisplayDto dto)
    {
        var (result, error) = await _users.SyncDisplayAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var currentUserId = GetUserId();
        if (currentUserId is null) return Unauthorized();

        var (success, error) = await _users.DeleteAsync(id, currentUserId.Value);
        if (!success) return BadRequest(new { message = error });
        return NoContent();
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
