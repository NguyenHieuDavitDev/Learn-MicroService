using PermissionsService.Entities;

namespace PermissionsService.Repositories;

public interface IPermissionRepository
{
    Task<List<Permission>> GetAllAsync();
    Task<(IReadOnlyList<Permission> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q);
    Task<IReadOnlyList<Permission>> SearchAllAsync(string? q);
    Task<Permission?> GetByIdAsync(Guid id);
    Task<Permission?> GetByCodeAsync(string code);
    Task<bool> CodeExistsAsync(string code, Guid? excludeId = null);
    Task<Permission> AddAsync(Permission permission);
    Task UpdateAsync(Permission permission);
    Task<bool> DeleteAsync(Guid id);
    Task<int> CountAsync();
}
