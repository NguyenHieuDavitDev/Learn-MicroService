using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InsuranceService.Dto;
using InsuranceService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace InsuranceService.Controllers;

[ApiController]
[Route("api/insurance-infos")]
[Authorize]
public class InsuranceInfosController : ControllerBase
{
    private readonly IInsuranceAppService _insurances;

    public InsuranceInfosController(IInsuranceAppService insurances) => _insurances = insurances;

    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? staffId,
        [FromQuery] byte? insuranceType,
        [FromQuery] byte? status)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            staffId = me;
        }

        return Ok(await _insurances.GetAllAsync(staffId, insuranceType, status));
    }

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<InsuranceInfoDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null,
        [FromQuery] Guid? staffId = null,
        [FromQuery] byte? insuranceType = null,
        [FromQuery] byte? status = null,
        [FromQuery] int? expiringDays = null)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            staffId = me;
        }

        return Ok(await _insurances.GetPagedAsync(
            new PagedQuery { Page = page, PageSize = pageSize, Q = q },
            staffId, insuranceType, status, expiringDays));
    }

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? q = null,
        [FromQuery] Guid? staffId = null,
        [FromQuery] byte? insuranceType = null,
        [FromQuery] byte? status = null,
        [FromQuery] int? expiringDays = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _insurances.ExportAsync(q, tabular, staffId, insuranceType, status, expiringDays);
            return TabularFileResult.File(bytes, tabular, "insurance");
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
            var bytes = await _insurances.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "insurance-template");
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
            var result = await _insurances.ImportAsync(stream, tabular);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("expiring")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetExpiring([FromQuery] int days = 30)
    {
        var list = await _insurances.GetExpiringAsync(days);
        if (User.IsInRole(AppRoles.Admin)) return Ok(list);
        var me = User.GetUserId();
        if (me is null) return Unauthorized();
        return Ok(list.Where(x => x.StaffId == me).ToList());
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (result, error) = await _insurances.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        if (!User.CanManageStaff(result!.StaffId)) return Forbid();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Create([FromBody] CreateInsuranceInfoDto dto)
    {
        if (!User.CanManageStaff(dto.StaffId)) return Forbid();
        var (result, error) = await _insurances.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateInsuranceInfoDto dto)
    {
        var (existing, findError) = await _insurances.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.StaffId) || !User.CanManageStaff(dto.StaffId)) return Forbid();

        var (result, error) = await _insurances.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (existing, findError) = await _insurances.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.StaffId)) return Forbid();

        var (success, error) = await _insurances.DeleteAsync(id);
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
