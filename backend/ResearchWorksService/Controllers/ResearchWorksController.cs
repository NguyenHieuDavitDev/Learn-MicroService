using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResearchWorksService.Dto;
using ResearchWorksService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace ResearchWorksService.Controllers;

[ApiController]
[Route("api/research-works")]
[Authorize]
public class ResearchWorksController : ControllerBase
{
    private readonly IResearchWorkAppService _works;

    public ResearchWorksController(IResearchWorkAppService works) => _works = works;

    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? staffId,
        [FromQuery] byte? researchType)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            staffId = me;
        }

        return Ok(await _works.GetAllAsync(staffId, researchType));
    }

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<ResearchWorkDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null,
        [FromQuery] Guid? staffId = null,
        [FromQuery] byte? researchType = null)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            staffId = me;
        }

        return Ok(await _works.GetPagedAsync(
            new PagedQuery { Page = page, PageSize = pageSize, Q = q }, staffId, researchType));
    }

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? q = null,
        [FromQuery] Guid? staffId = null,
        [FromQuery] byte? researchType = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _works.ExportAsync(q, tabular, staffId, researchType);
            return TabularFileResult.File(bytes, tabular, "research-works");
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
            var bytes = await _works.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "research-works-template");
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
            var result = await _works.ImportAsync(stream, tabular);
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
        var (result, error) = await _works.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        if (!User.CanManageStaff(result!.StaffId)) return Forbid();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Create([FromBody] CreateResearchWorkDto dto)
    {
        if (!User.CanManageStaff(dto.StaffId)) return Forbid();
        var (result, error) = await _works.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateResearchWorkDto dto)
    {
        var (existing, findError) = await _works.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.StaffId) || !User.CanManageStaff(dto.StaffId)) return Forbid();

        var (result, error) = await _works.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (existing, findError) = await _works.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.StaffId)) return Forbid();

        var (success, error) = await _works.DeleteAsync(id);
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
