using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ContractsService.Dto;
using ContractsService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace ContractsService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ContractsController : ControllerBase
{
    private readonly IContractAppService _contracts;

    public ContractsController(IContractAppService contracts) => _contracts = contracts;

    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll(
        [FromQuery] byte? status,
        [FromQuery] Guid? typeItemId,
        [FromQuery] Guid? userId,
        [FromQuery] bool? unassignedOnly)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            // Người dùng thường chỉ xem HĐ của mình (không xem pool)
            userId = me;
            unassignedOnly = null;
        }

        return Ok(await _contracts.GetAllAsync(status, typeItemId, userId, unassignedOnly));
    }

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<ContractDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null,
        [FromQuery] byte? status = null,
        [FromQuery] Guid? typeItemId = null,
        [FromQuery] Guid? userId = null,
        [FromQuery] bool? unassignedOnly = null,
        [FromQuery] int? expiringDays = null)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            userId = me;
            unassignedOnly = null;
        }

        return Ok(await _contracts.GetPagedAsync(
            new PagedQuery { Page = page, PageSize = pageSize, Q = q },
            status, typeItemId, userId, unassignedOnly, expiringDays));
    }

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? q = null,
        [FromQuery] byte? status = null,
        [FromQuery] Guid? typeItemId = null,
        [FromQuery] Guid? userId = null,
        [FromQuery] bool? unassignedOnly = null,
        [FromQuery] int? expiringDays = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _contracts.ExportAsync(q, tabular, status, typeItemId, userId, unassignedOnly, expiringDays);
            return TabularFileResult.File(bytes, tabular, "contracts");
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
            var bytes = await _contracts.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "contracts-template");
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
            var result = await _contracts.ImportAsync(stream, tabular);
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
        var list = await _contracts.GetExpiringAsync(days);
        if (User.IsInRole(AppRoles.Admin)) return Ok(list);
        var me = User.GetUserId();
        if (me is null) return Unauthorized();
        return Ok(list.Where(x => x.UserId == me).ToList());
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (result, error) = await _contracts.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        if (result!.UserId is Guid uid)
        {
            if (!User.CanManageStaff(uid)) return Forbid();
        }
        else if (!User.IsInRole(AppRoles.Admin))
        {
            return Forbid();
        }

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Create([FromBody] CreateContractDto dto)
    {
        if (dto.UserId is Guid uid)
        {
            if (!User.CanManageStaff(uid)) return Forbid();
        }
        else if (!User.IsInRole(AppRoles.Admin))
        {
            // Tự tạo HĐ → gán vào chính mình
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            dto = dto with { UserId = me };
        }

        var (result, error) = await _contracts.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateContractDto dto)
    {
        var (existing, findError) = await _contracts.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });

        if (existing!.UserId is Guid existingUid)
        {
            if (!User.CanManageStaff(existingUid)) return Forbid();
        }
        else if (!User.IsInRole(AppRoles.Admin))
        {
            return Forbid();
        }

        if (dto.UserId is Guid newUid && !User.CanManageStaff(newUid))
            return Forbid();

        // Người dùng thường không được gỡ HĐ khỏi mình / chuyển sang người khác
        if (!User.IsInRole(AppRoles.Admin) && dto.UserId != existing.UserId)
            return Forbid();

        var (result, error) = await _contracts.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    /// <summary>Gán / gỡ hợp đồng khỏi hồ sơ nhân sự (kéo-thả trên CV) — Admin.</summary>
    [HttpPut("{id:guid}/assign")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignContractDto dto)
    {
        var (result, error) = await _contracts.AssignAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (existing, findError) = await _contracts.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });

        if (existing!.UserId is Guid uid)
        {
            if (!User.CanManageStaff(uid)) return Forbid();
        }
        else if (!User.IsInRole(AppRoles.Admin))
        {
            return Forbid();
        }

        var (success, error) = await _contracts.DeleteAsync(id);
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
