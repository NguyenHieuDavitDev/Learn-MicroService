using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QaService.Dto;
using QaService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace QaService.Controllers;

[ApiController]
[Route("api/qa")]
[Authorize]
public class QaController(IQaAppService qa) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? askerId,
        [FromQuery] byte? category,
        [FromQuery] byte? status)
    {
        var list = await qa.GetAllAsync(askerId, category, status);
        if (User.IsInRole(AppRoles.Admin)) return Ok(list);

        var me = User.GetUserId();
        if (me is null) return Unauthorized();
        return Ok(list.Where(x =>
            (x.IsPublic && x.Status == 3) || x.AskerId == me).ToList());
    }

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<QaItemDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null,
        [FromQuery] Guid? askerId = null,
        [FromQuery] byte? category = null,
        [FromQuery] byte? status = null,
        [FromQuery] bool? isFeatured = null,
        [FromQuery] bool? isPublic = null)
    {
        var result = await qa.GetPagedAsync(
            new PagedQuery { Page = page, PageSize = pageSize, Q = q },
            askerId, category, status, isFeatured, isPublic);

        if (User.IsInRole(AppRoles.Admin)) return Ok(result);

        var me = User.GetUserId();
        if (me is null) return Unauthorized();
        var filtered = result.Items.Where(x =>
            (x.IsPublic && x.Status == 3) || x.AskerId == me).ToList();
        return Ok(new PagedResultDto<QaItemDto>(
            filtered, result.Page, result.PageSize, filtered.Count,
            filtered.Count == 0 ? 0 : 1));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (result, error) = await qa.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        if (!User.IsInRole(AppRoles.Admin)
            && !(result!.IsPublic && result.Status == 3)
            && !User.CanManageStaff(result.AskerId))
            return Forbid();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Create([FromBody] CreateQaItemDto dto)
    {
        if (!User.CanManageStaff(dto.AskerId)) return Forbid();
        if (dto.ResponderId is Guid rid && !User.IsInRole(AppRoles.Admin)
            && !User.CanManageStaff(rid) && User.GetUserId() != rid)
            return Forbid();

        var (result, error) = await qa.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateQaItemDto dto)
    {
        var (existing, findError) = await qa.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.AskerId) && !User.IsInRole(AppRoles.Admin))
            return Forbid();
        if (!User.CanManageStaff(dto.AskerId)) return Forbid();

        var (result, error) = await qa.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (existing, findError) = await qa.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.AskerId)) return Forbid();

        var (success, error) = await qa.DeleteAsync(id);
        if (!success) return BadRequest(new { message = error });
        return NoContent();
    }

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? q = null,
        [FromQuery] Guid? askerId = null,
        [FromQuery] byte? category = null,
        [FromQuery] byte? status = null,
        [FromQuery] bool? isFeatured = null,
        [FromQuery] bool? isPublic = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await qa.ExportAsync(q, tabular, askerId, category, status, isFeatured, isPublic);
            return TabularFileResult.File(bytes, tabular, "qa");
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
            return TabularFileResult.File(await qa.GetImportTemplateAsync(tabular), tabular, "qa-template");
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
            var tabular = string.IsNullOrWhiteSpace(format)
                ? Path.GetExtension(file.FileName).ToLowerInvariant() switch
                {
                    ".csv" => TabularFormat.Csv,
                    ".xlsx" => TabularFormat.Xlsx,
                    _ => throw new ArgumentException("File phải là .csv hoặc .xlsx"),
                }
                : TabularFormatParser.Parse(format);
            await using var stream = file.OpenReadStream();
            return Ok(await qa.ImportAsync(stream, tabular));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
