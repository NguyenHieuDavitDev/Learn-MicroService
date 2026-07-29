using LessonsService.Dto;
using LessonsService.Messaging;
using LessonsService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace LessonsService.Controllers;

[ApiController]
[Route("api/lessons")]
[Authorize]
public class LessonsController(
    ILessonAppService lessons,
    IChaptersApiClient chapters) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? chapterId, [FromQuery] byte? status)
    {
        var list = await lessons.GetAllAsync(chapterId, status);
        if (User.IsInRole(AppRoles.Admin)) return Ok(list);
        var me = User.GetUserId();
        return me is null
            ? Unauthorized()
            : Ok(list.Where(x => x.StaffId == me).ToList());
    }

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null,
        [FromQuery] Guid? chapterId = null,
        [FromQuery] byte? status = null)
    {
        var result = await lessons.GetPagedAsync(
            new PagedQuery { Page = page, PageSize = pageSize, Q = q },
            chapterId, status);
        if (User.IsInRole(AppRoles.Admin)) return Ok(result);

        var me = User.GetUserId();
        if (me is null) return Unauthorized();
        var filtered = result.Items.Where(x => x.StaffId == me).ToList();
        return Ok(new PagedResultDto<LessonDto>(
            filtered, result.Page, result.PageSize, filtered.Count,
            filtered.Count == 0 ? 0 : 1));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (result, error) = await lessons.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        if (result!.StaffId is Guid staffId && !User.CanManageStaff(staffId)) return Forbid();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Create(CreateLessonDto dto)
    {
        var chapter = await chapters.GetByIdAsync(dto.ChapterId);
        if (chapter is null) return BadRequest(new { message = "Không tìm thấy chương học" });
        if (chapter.StaffId is Guid staffId && !User.CanManageStaff(staffId)) return Forbid();

        var (result, error) = await lessons.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Update(Guid id, UpdateLessonDto dto)
    {
        var (existing, findError) = await lessons.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (existing!.StaffId is Guid oldStaff && !User.CanManageStaff(oldStaff)) return Forbid();

        var chapter = await chapters.GetByIdAsync(dto.ChapterId);
        if (chapter is null) return BadRequest(new { message = "Không tìm thấy chương học" });
        if (chapter.StaffId is Guid staffId && !User.CanManageStaff(staffId)) return Forbid();

        var (result, error) = await lessons.UpdateAsync(id, dto);
        return error is null ? Ok(result) : BadRequest(new { message = error });
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (existing, findError) = await lessons.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (existing!.StaffId is Guid staffId && !User.CanManageStaff(staffId)) return Forbid();
        var (success, error) = await lessons.DeleteAsync(id);
        return success ? NoContent() : BadRequest(new { message = error });
    }

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? q = null,
        [FromQuery] Guid? chapterId = null,
        [FromQuery] byte? status = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            return TabularFileResult.File(
                await lessons.ExportAsync(q, tabular, chapterId, status),
                tabular, "lessons");
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("import-template")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> ImportTemplate([FromQuery] string format = "xlsx")
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            return TabularFileResult.File(
                await lessons.GetImportTemplateAsync(tabular), tabular, "lessons-template");
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("import")]
    [Authorize(Roles = AppRoles.Admin)]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Import(IFormFile file, [FromQuery] string? format = null)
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
            return Ok(await lessons.ImportAsync(stream, tabular));
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
