using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CertificatesService.Dto;
using CertificatesService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace CertificatesService.Controllers;

[ApiController]
[Route("api/certificates")]
[Authorize]
public class CertificatesController : ControllerBase
{
    private readonly ICertificateAppService _certificates;

    public CertificatesController(ICertificateAppService certificates) => _certificates = certificates;

    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? staffId,
        [FromQuery] byte? certificateType)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            staffId = me;
        }

        return Ok(await _certificates.GetAllAsync(staffId, certificateType));
    }

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<CertificateDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null,
        [FromQuery] Guid? staffId = null,
        [FromQuery] byte? certificateType = null,
        [FromQuery] int? expiringDays = null)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            staffId = me;
        }

        return Ok(await _certificates.GetPagedAsync(
            new PagedQuery { Page = page, PageSize = pageSize, Q = q },
            staffId, certificateType, expiringDays));
    }

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? q = null,
        [FromQuery] Guid? staffId = null,
        [FromQuery] byte? certificateType = null,
        [FromQuery] int? expiringDays = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _certificates.ExportAsync(q, tabular, staffId, certificateType, expiringDays);
            return TabularFileResult.File(bytes, tabular, "certificates");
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
            var bytes = await _certificates.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "certificates-template");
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
            var result = await _certificates.ImportAsync(stream, tabular);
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
        var list = await _certificates.GetExpiringAsync(days);
        if (User.IsInRole(AppRoles.Admin)) return Ok(list);
        var me = User.GetUserId();
        if (me is null) return Unauthorized();
        return Ok(list.Where(x => x.StaffId == me).ToList());
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (result, error) = await _certificates.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        if (!User.CanManageStaff(result!.StaffId)) return Forbid();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Create([FromBody] CreateCertificateDto dto)
    {
        if (!User.CanManageStaff(dto.StaffId)) return Forbid();
        var (result, error) = await _certificates.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCertificateDto dto)
    {
        var (existing, findError) = await _certificates.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.StaffId) || !User.CanManageStaff(dto.StaffId)) return Forbid();

        var (result, error) = await _certificates.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (existing, findError) = await _certificates.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.StaffId)) return Forbid();

        var (success, error) = await _certificates.DeleteAsync(id);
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
