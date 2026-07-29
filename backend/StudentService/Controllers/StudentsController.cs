using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;
using StudentService.Dto;
using StudentService.Services;

namespace StudentService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StudentsController : ControllerBase
{
    private readonly IStudentAppService _studentService;

    public StudentsController(IStudentAppService studentService) => _studentService = studentService;

    [HttpGet]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<IEnumerable<StudentDto>>> GetAll() =>
        Ok(await _studentService.GetAllAsync());

    [HttpGet("paged")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<PagedResultDto<StudentDto>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? q = null) =>
        Ok(await _studentService.GetPagedAsync(new PagedQuery { Page = page, PageSize = pageSize, Q = q }));

    [HttpGet("export")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Export([FromQuery] string format = "xlsx", [FromQuery] string? q = null)
    {
        try
        {
            var tabular = TabularFormatParser.Parse(format);
            var bytes = await _studentService.ExportAsync(q, tabular);
            return TabularFileResult.File(bytes, tabular, "students");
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
            var bytes = await _studentService.GetImportTemplateAsync(tabular);
            return TabularFileResult.File(bytes, tabular, "students-template");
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
            var result = await _studentService.ImportAsync(stream, tabular);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("next-code")]
    [Authorize(Roles = AppRoles.AdminOrTeacher)]
    public async Task<ActionResult<NextStudentCodeDto>> GetNextCode()
    {
        var code = await _studentService.GetNextStudentCodeAsync();
        return Ok(new NextStudentCodeDto(code));
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = AppRoles.All)]
    public async Task<ActionResult<StudentDto>> GetById(int id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null)
            return NotFound(new { message = $"Không tìm thấy học viên với Id = {id}" });
        return Ok(student);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.AdminOrTeacher)]
    public async Task<ActionResult<StudentDto>> Create([FromBody] CreateStudentDto dto)
    {
        var (result, error) = await _studentService.CreateAsync(dto);
        if (error is not null) return Conflict(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrTeacher)]
    public async Task<ActionResult<StudentDto>> Update(int id, [FromBody] UpdateStudentDto dto)
    {
        var (result, error) = await _studentService.UpdateAsync(id, dto);
        if (error is null) return Ok(result);
        if (error.Contains("Không tìm thấy")) return NotFound(new { message = error });
        return Conflict(new { message = error });
    }

    [HttpPatch("{id:int}/class-room")]
    [Authorize(Roles = AppRoles.AdminOrTeacher)]
    public async Task<ActionResult<StudentDto>> PatchClassRoom(int id, [FromBody] UpdateStudentClassRoomDto dto)
    {
        var (result, error) = await _studentService.UpdateClassRoomIdAsync(id, dto.ClassRoomId);
        if (error is null) return Ok(result);
        if (error.Contains("Không tìm thấy")) return NotFound(new { message = error });
        return BadRequest(new { message = error });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrTeacher)]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _studentService.DeleteAsync(id);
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
