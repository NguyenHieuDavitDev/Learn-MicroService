using ClassService.Dto;
using Shared.ImportExport;
using Shared.Pagination;

namespace ClassService.Services;

public interface IClassAppService
{
    Task<IEnumerable<ClassRoomDto>> GetAllAsync();
    Task<PagedResultDto<ClassRoomDto>> GetPagedAsync(PagedQuery query);
    Task<byte[]> ExportAsync(string? q, TabularFormat format);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<ClassRoomDetailDto?> GetDetailAsync(int id);
    Task<(ClassRoomDto? Result, string? Error)> CreateAsync(CreateClassRoomDto dto);
    Task<(ClassRoomDto? Result, string? Error)> UpdateAsync(int id, UpdateClassRoomDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
    Task<(ClassRoomDetailDto? Result, string? Error)> EnrollStudentsAsync(int classId, EnrollStudentsDto dto);
    Task<(bool Success, string? Error)> UnenrollStudentAsync(int classId, int studentId);
}
