using ClassService.Entities;

namespace ClassService.Repositories;

public interface IClassRepository
{
    Task<(IReadOnlyList<ClassRoom> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q);
    Task<IReadOnlyList<ClassRoom>> SearchAllAsync(string? q);
    Task<IEnumerable<ClassRoom>> GetAllAsync();
    Task<ClassRoom?> GetByIdAsync(int id);
    Task<ClassRoom?> GetByIdWithEnrollmentsAsync(int id);
    Task<ClassRoom?> GetByClassCodeAsync(string classCode);
    Task<ClassRoom> CreateAsync(ClassRoom classRoom);
    Task<ClassRoom?> UpdateAsync(int id, ClassRoom classRoom);
    Task<bool> DeleteAsync(int id);
    Task<bool> IsStudentEnrolledAsync(int classId, int studentId);
    Task<ClassEnrollment?> EnrollStudentAsync(int classId, int studentId);
    Task<bool> UnenrollStudentAsync(int classId, int studentId);
    Task<int?> GetClassIdByStudentIdAsync(int studentId);
    Task<int> GetEnrollmentCountAsync(int classId);
}
