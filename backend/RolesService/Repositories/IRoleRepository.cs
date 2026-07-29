using RolesService.Entities;

namespace RolesService.Repositories;

public interface IRoleRepository
{
    Task<(IReadOnlyList<AppRole> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q);
    Task<IReadOnlyList<AppRole>> SearchAllAsync(string? q);
    Task<List<AppRole>> GetAllAsync();
    Task<AppRole?> GetByIdAsync(int id);
    Task<AppRole?> GetByNameAsync(string name);
    Task<bool> NameExistsAsync(string name, int? excludeId = null);
    Task<AppRole> AddAsync(AppRole role);
    Task UpdateAsync(AppRole role);
    Task<bool> DeleteAsync(int id);
    Task<int> CountAsync();
    Task<List<Guid>> GetPermissionIdsAsync(int roleId);
    Task<Dictionary<int, List<Guid>>> GetPermissionIdsByRoleIdsAsync(IEnumerable<int> roleIds);
    Task SetPermissionsAsync(int roleId, IReadOnlyList<Guid> permissionIds);
}
