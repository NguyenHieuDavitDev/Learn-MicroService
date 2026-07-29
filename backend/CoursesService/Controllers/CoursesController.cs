using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CoursesService.Dto;
using CoursesService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace CoursesService.Controllers;

[ApiController]
[Route("api/courses")]
[Authorize]
public class CoursesController : ControllerBase
{
    private readonly ICourseAppService _courses;

    public CoursesController(ICourseAppService courses) => _courses = courses;

    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? staffId,
        [FromQuery] byte? courseType,
        [FromQuery] byte? status)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            staffId = me;
        }

        return Ok(await _courses.GetAllAsync(staffId, courseType, status));
    }

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<CourseDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null,
        [FromQuery] Guid? staffId = null,
        [FromQuery] byte? courseType = null,
        [FromQuery] byte? status = null)
    {
        if (!User.IsInRole(AppRoles.Admin))
        {
            var me = User.GetUserId();
            if (me is null) return Unauthorized();
            staffId = me;
        }

        return Ok(await _courses.GetPagedAsync(
            new PagedQuery { Page = page, PageSize = pageSize, Q = q },
            staffId, courseType, status));
    }

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export(
        [FromQuery] string format = "xlsx",
        [FromQuery] string? q = null,
        [FromQuery] Guid? staffId = null,
        [FromQuery] byte? courseType = null,
        [FromQuery] byte? status = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _courses.ExportAsync(q, tabular, staffId, courseType, status);
            return TabularFileResult.File(bytes, tabular, "courses");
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
            var bytes = await _courses.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "courses-template");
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
            var result = await _courses.ImportAsync(stream, tabular);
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
        var (result, error) = await _courses.GetByIdAsync(id);
        if (error is not null) return NotFound(new { message = error });
        if (!User.CanManageStaff(result!.StaffId)) return Forbid();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Create([FromBody] CreateCourseDto dto)
    {
        if (!User.CanManageStaff(dto.StaffId)) return Forbid();
        var (result, error) = await _courses.CreateAsync(dto);
        if (error is not null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCourseDto dto)
    {
        var (existing, findError) = await _courses.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.StaffId) || !User.CanManageStaff(dto.StaffId)) return Forbid();

        var (result, error) = await _courses.UpdateAsync(id, dto);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (existing, findError) = await _courses.GetByIdAsync(id);
        if (findError is not null) return NotFound(new { message = findError });
        if (!User.CanManageStaff(existing!.StaffId)) return Forbid();

        var (success, error) = await _courses.DeleteAsync(id);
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
