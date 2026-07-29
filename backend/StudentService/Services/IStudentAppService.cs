using Shared.ImportExport;
using Shared.Pagination;
using StudentService.Dto;

namespace StudentService.Services;

public interface IStudentAppService
{
    Task<IReadOnlyList<StudentDto>> GetAllAsync();
    Task<PagedResultDto<StudentDto>> GetPagedAsync(PagedQuery query);
    Task<StudentDto?> GetByIdAsync(int id);
    Task<string> GetNextStudentCodeAsync();
    Task<(StudentDto? Result, string? Error)> CreateAsync(CreateStudentDto dto);
    Task<(StudentDto? Result, string? Error)> UpdateAsync(int id, UpdateStudentDto dto);
    Task<(StudentDto? Result, string? Error)> UpdateClassRoomIdAsync(int id, int? classRoomId);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
    Task<byte[]> ExportAsync(string? q, TabularFormat format);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
}
