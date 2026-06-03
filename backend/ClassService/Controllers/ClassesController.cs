using Microsoft.AspNetCore.Mvc;
using ClassService.DTOs;
using ClassService.Services;

namespace ClassService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClassesController : ControllerBase
{
    private readonly IClassAppService _service;

    public ClassesController(IClassAppService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ClassRoomDto>>> GetAll() =>
        Ok(await _service.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClassRoomDetailDto>> GetById(int id)
    {
        var detail = await _service.GetDetailAsync(id);
        if (detail is null) return NotFound(new { message = $"Không tìm thấy lớp Id = {id}" });
        return Ok(detail);
    }

    [HttpPost]
    public async Task<ActionResult<ClassRoomDto>> Create([FromBody] CreateClassRoomDto dto)
    {
        var (result, error) = await _service.CreateAsync(dto);
        if (error is not null) return Conflict(new { message = error });
        return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ClassRoomDto>> Update(int id, [FromBody] UpdateClassRoomDto dto)
    {
        var (result, error) = await _service.UpdateAsync(id, dto);
        if (error is null) return Ok(result);
        if (error.Contains("Không tìm thấy")) return NotFound(new { message = error });
        return Conflict(new { message = error });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _service.DeleteAsync(id);
        if (!success) return NotFound(new { message = error });
        return NoContent();
    }

    [HttpPost("{id:int}/students")]
    public async Task<ActionResult<ClassRoomDetailDto>> EnrollStudents(int id, [FromBody] EnrollStudentsDto dto)
    {
        var (result, error) = await _service.EnrollStudentsAsync(id, dto);
        if (error is null) return Ok(result);
        if (error.Contains("Không tìm thấy lớp")) return NotFound(new { message = error });
        return BadRequest(new { message = error });
    }

    [HttpDelete("{id:int}/students/{studentId:int}")]
    public async Task<IActionResult> UnenrollStudent(int id, int studentId)
    {
        var (success, error) = await _service.UnenrollStudentAsync(id, studentId);
        if (!success) return NotFound(new { message = error });
        return NoContent();
    }
}
