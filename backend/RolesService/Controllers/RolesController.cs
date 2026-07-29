using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RolesService.Dto;
using RolesService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace RolesService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RolesController : ControllerBase
{
    private readonly IRoleAppService _roles;

    public RolesController(IRoleAppService roles) => _roles = roles;

    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll() =>
        Ok(await _roles.GetAllAsync());

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<RoleDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null) =>
        Ok(await _roles.GetPagedAsync(new PagedQuery { Page = page, PageSize = pageSize, Q = q }));

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export([FromQuery] string format = "xlsx", [FromQuery] string? q = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _roles.ExportAsync(q, tabular);
            return TabularFileResult.File(bytes, tabular, "roles");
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
            var bytes = await _roles.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "roles-template");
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
            var result = await _roles.ImportAsync(stream, tabular);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetById(int id)
    {
        var (result, error) = await _roles.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        return Ok(result);
    }

    [HttpGet("by-name/{name}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetByName(string name)
    {
        var (result, error) = await _roles.GetByNameAsync(name);
        if (error is not null) return NotFound(new { message = error });
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create([FromBody] CreateRoleDto dto)
    {
        var (result, error) = await _roles.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateRoleDto dto)
    {
        var (result, error) = await _roles.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _roles.DeleteAsync(id);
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
