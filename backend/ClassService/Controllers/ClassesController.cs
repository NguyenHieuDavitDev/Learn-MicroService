using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ClassService.Dto;
using ClassService.Services;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace ClassService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ClassesController : ControllerBase
{
    private readonly IClassAppService _service;

    public ClassesController(IClassAppService service) => _service = service;

    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<IEnumerable<ClassRoomDto>>> GetAll() =>
        Ok(await _service.GetAllAsync());

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<ClassRoomDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null) =>
        Ok(await _service.GetPagedAsync(new PagedQuery { Page = page, PageSize = pageSize, Q = q }));

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export([FromQuery] string format = "xlsx", [FromQuery] string? q = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _service.ExportAsync(q, tabular);
            return TabularFileResult.File(bytes, tabular, "classes");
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
            var bytes = await _service.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "classes-template");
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
            var result = await _service.ImportAsync(stream, tabular);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<ClassRoomDetailDto>> GetById(int id)
    {
        var detail = await _service.GetDetailAsync(id);
        if (detail is null) return NotFound(new { message = $"Không tìm thấy lớp Id = {id}" });
        return Ok(detail);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.AdminOrTeacher)]
    public async Task<ActionResult<ClassRoomDto>> Create([FromBody] CreateClassRoomDto dto)
    {
        var (result, error) = await _service.CreateAsync(dto);
        if (error is not null) return Conflict(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrTeacher)]
    public async Task<ActionResult<ClassRoomDto>> Update(int id, [FromBody] UpdateClassRoomDto dto)
    {
        var (result, error) = await _service.UpdateAsync(id, dto);
        if (error is null) return Ok(result);
        if (error.Contains("Không tìm thấy")) return NotFound(new { message = error });
        return Conflict(new { message = error });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrTeacher)]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _service.DeleteAsync(id);
        if (!success) return NotFound(new { message = error });
        return NoContent();
    }

    [HttpPost("{id:int}/students")]
    [Authorize(Roles = AppRoles.AdminOrTeacher)]
    public async Task<ActionResult<ClassRoomDetailDto>> EnrollStudents(int id, [FromBody] EnrollStudentsDto dto)
    {
        var (result, error) = await _service.EnrollStudentsAsync(id, dto);
        if (error is null) return Ok(result);
        if (error.Contains("Không tìm thấy lớp")) return NotFound(new { message = error });
        return BadRequest(new { message = error });
    }

    [HttpDelete("{id:int}/students/{studentId:int}")]
    [Authorize(Roles = AppRoles.AdminOrTeacher)]
    public async Task<IActionResult> UnenrollStudent(int id, int studentId)
    {
        var (success, error) = await _service.UnenrollStudentAsync(id, studentId);
        if (!success) return NotFound(new { message = error });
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
