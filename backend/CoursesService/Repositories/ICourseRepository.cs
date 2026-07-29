using CoursesService.Entities;

namespace CoursesService.Repositories;

public interface ICourseRepository
{
    Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? staffId = null,
        byte? courseType = null, byte? status = null);
    Task<IReadOnlyList<Course>> SearchAllAsync(
        string? q, Guid? staffId = null, byte? courseType = null, byte? status = null);
    Task<List<Course>> GetAllAsync(Guid? staffId = null, byte? courseType = null, byte? status = null);
    Task<Course?> GetByIdAsync(Guid id);
    Task<Course> AddAsync(Course entity);
    Task UpdateAsync(Course entity);
    Task<bool> DeleteAsync(Guid id);
}
