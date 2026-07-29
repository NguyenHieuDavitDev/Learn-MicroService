using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ChaptersService.Dto;
using ChaptersService.Messaging;
using ChaptersService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace ChaptersService.Controllers;

[ApiController]
[Route("api/chapters")]
[Authorize]
public class ChaptersController : ControllerBase
{
    private readonly IChapterAppService _chapters;
    private readonly ICoursesApiClient _courses;

    public ChaptersController(IChapterAppService chapters, ICoursesApiClient courses)
    {
        _chapters = chapters;
        _courses = courses;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? courseId,
        [FromQuery] byte? status)
    {
        var list = await _chapters.GetAllAsync(courseId, status);
        if (User.IsInRole(AppRoles.Admin)) return Ok(list);

        var me = User.GetUserId();
        if (me is null) return Unauthorized();
        return Ok(list.Where(x => x.StaffId == me).ToList());
    }

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<ChapterDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null,
        [FromQuery] Guid? courseId = null,
        [FromQuery] byte? status = null)
    {
        var result = await _chapters.GetPagedAsync(
            new PagedQuery { Page = page, PageSize = pageSize, Q = q },
            courseId, status);

        if (User.IsInRole(AppRoles.Admin)) return Ok(result);

        var me = User.GetUserId();
        if (me is null) return Unauthorized();
        var filtered = result.Items.Where(x => x.StaffId == me).ToList();
        return Ok(new PagedResultDto<ChapterDto>(
            filtered, result.Page, result.PageSize, filtered.Count,
            filtered.Count == 0 ? 0 : 1));
    }

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? q = null,
        [FromQuery] Guid? courseId = null,
        [FromQuery] byte? status = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _chapters.ExportAsync(q, tabular, courseId, status);
            return TabularFileResult.File(bytes, tabular, "chapters");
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
            var bytes = await _chapters.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "chapters-template");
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
            var result = await _chapters.ImportAsync(stream, tabular);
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
        var (result, error) = await _chapters.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        if (result!.StaffId is Guid staffId && !User.CanManageStaff(staffId)) return Forbid();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Create([FromBody] CreateChapterDto dto)
    {
        var course = await _courses.GetByIdAsync(dto.CourseId);
        if (course is null) return BadRequest(new { message = "Không tìm thấy khoá học (CourseId)" });
        if (!User.CanManageStaff(course.StaffId)) return Forbid();

        var (result, error) = await _chapters.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateChapterDto dto)
    {
        var (existing, findError) = await _chapters.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (existing!.StaffId is Guid existingStaff && !User.CanManageStaff(existingStaff)) return Forbid();

        var course = await _courses.GetByIdAsync(dto.CourseId);
        if (course is null) return BadRequest(new { message = "Không tìm thấy khoá học (CourseId)" });
        if (!User.CanManageStaff(course.StaffId)) return Forbid();

        var (result, error) = await _chapters.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (existing, findError) = await _chapters.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (existing!.StaffId is Guid staffId && !User.CanManageStaff(staffId)) return Forbid();

        var (success, error) = await _chapters.DeleteAsync(id);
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
