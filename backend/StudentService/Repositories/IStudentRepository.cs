using StudentService.Entities;

namespace StudentService.Repositories;

public interface IStudentRepository
{
    Task<(IReadOnlyList<Student> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q);
    Task<IReadOnlyList<Student>> SearchAllAsync(string? q);
    Task<IEnumerable<Student>> GetAllAsync();
    Task<Student?> GetByIdAsync(int id);
    Task<Student?> GetByStudentCodeAsync(string studentCode);
    Task<string> GetNextStudentCodeAsync();
    Task<Student> CreateAsync(Student student);
    Task<Student?> UpdateAsync(int id, Student student);
    Task<Student?> UpdateClassAssignmentAsync(int id, int? classRoomId, string? classCode, string? className);
    Task<int> UpdateClassInfoByClassRoomIdAsync(int classRoomId, string classCode, string className);
    Task<int> ClearClassByClassRoomIdAsync(int classRoomId);
    Task<bool> DeleteAsync(int id);
}
