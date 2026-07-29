using DepartmentsService.Entities;

namespace DepartmentsService.Repositories;

public interface IDepartmentRepository
{
    Task<(IReadOnlyList<Department> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q);
    Task<IReadOnlyList<Department>> SearchAllAsync(string? q);
    Task<List<Department>> GetAllAsync();
    Task<Department?> GetByIdAsync(Guid id);
    Task<Department?> GetByCodeAsync(string code);
    Task<bool> CodeExistsAsync(string code, Guid? excludeId = null);
    Task<bool> ExistsAsync(Guid id);
    Task<int> CountChildrenAsync(Guid parentId);
    Task<Department> AddAsync(Department department);
    Task UpdateAsync(Department department);
    Task<bool> DeleteAsync(Guid id);
    Task<int> CountAsync();
}
