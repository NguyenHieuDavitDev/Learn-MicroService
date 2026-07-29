using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PermissionsService.Dto;
using PermissionsService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace PermissionsService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PermissionsController : ControllerBase
{
    private readonly IPermissionAppService _permissions;

    public PermissionsController(IPermissionAppService permissions) => _permissions = permissions;

    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll() =>
        Ok(await _permissions.GetAllAsync());

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<PermissionDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null) =>
        Ok(await _permissions.GetPagedAsync(new PagedQuery { Page = page, PageSize = pageSize, Q = q }));

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export([FromQuery] string format = "xlsx", [FromQuery] string? q = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _permissions.ExportAsync(q, tabular);
            return TabularFileResult.File(bytes, tabular, "permissions");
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
            var bytes = await _permissions.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "permissions-template");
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
            var result = await _permissions.ImportAsync(stream, tabular);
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
        var (result, error) = await _permissions.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        return Ok(result);
    }

    [HttpGet("by-code/{code}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetByCode(string code)
    {
        var (result, error) = await _permissions.GetByCodeAsync(code);
        if (error is not null) return NotFound(new { message = error });
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create([FromBody] CreatePermissionDto dto)
    {
        var (result, error) = await _permissions.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePermissionDto dto)
    {
        var (result, error) = await _permissions.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (success, error) = await _permissions.DeleteAsync(id);
        if (!success) return BadRequest(new { message = error });
        return NoContent();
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
