using Microsoft.AspNetCore.Mvc;
using StudentService.DTOs;
using StudentService.Services;

namespace StudentService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StudentsController : ControllerBase
{
    private readonly IStudentAppService _studentService;

    public StudentsController(IStudentAppService studentService) => _studentService = studentService;

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<StudentDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20) =>
        Ok(await _studentService.GetPagedAsync(page, pageSize));

    [HttpGet("next-code")]
    public async Task<ActionResult<NextStudentCodeDto>> GetNextCode()
    {
        var code = await _studentService.GetNextStudentCodeAsync();
        return Ok(new NextStudentCodeDto(code));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StudentDto>> GetById(int id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null)
            return NotFound(new { message = $"Không tìm thấy sinh viên với Id = {id}" });
        return Ok(student);
    }

    [HttpPost]
    public async Task<ActionResult<StudentDto>> Create([FromBody] CreateStudentDto dto)
    {
        var (result, error) = await _studentService.CreateAsync(dto);
        if (error is not null) return Conflict(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<StudentDto>> Update(int id, [FromBody] UpdateStudentDto dto)
    {
        var (result, error) = await _studentService.UpdateAsync(id, dto);
        if (error is null) return Ok(result);
        if (error.Contains("Không tìm thấy")) return NotFound(new { message = error });
        return Conflict(new { message = error });
    }

    [HttpPatch("{id:int}/class-room")]
    public async Task<ActionResult<StudentDto>> PatchClassRoom(int id, [FromBody] UpdateStudentClassRoomDto dto)
    {
        var (result, error) = await _studentService.UpdateClassRoomIdAsync(id, dto.ClassRoomId);
        if (error is null) return Ok(result);
        if (error.Contains("Không tìm thấy")) return NotFound(new { message = error });
        return BadRequest(new { message = error });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _studentService.DeleteAsync(id);
        if (!success) return NotFound(new { message = error });
        return NoContent();
    }
}
