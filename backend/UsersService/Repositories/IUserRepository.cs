using UsersService.Entities;

namespace UsersService.Repositories;

public interface IUserRepository
{
    Task<(IReadOnlyList<AppUser> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q);
    Task<IReadOnlyList<AppUser>> SearchAllAsync(string? q);
    Task<List<AppUser>> GetAllAsync();
    Task<AppUser?> GetByIdAsync(Guid id);
    Task<AppUser?> GetByUsernameAsync(string username);
    Task<bool> UsernameExistsAsync(string username, Guid? excludeId = null);
    Task<bool> EmailExistsAsync(string email, Guid? excludeId = null);
    Task<bool> StudentIdLinkedAsync(int studentId, Guid? excludeUserId = null);
    Task<AppUser?> GetByStudentIdAsync(int studentId);
    Task<int> CountByRoleIdAsync(int roleId, bool activeOnly = true);
    Task<AppUser> AddAsync(AppUser user);
    Task UpdateAsync(AppUser user);
    Task<bool> SoftDeleteAsync(Guid id);
    Task<int> CountAsync();
    Task<List<Guid>> GetPositionIdsAsync(Guid userId);
    Task<Dictionary<Guid, List<Guid>>> GetPositionIdsByUserIdsAsync(IEnumerable<Guid> userIds);
    Task SetPositionsAsync(Guid userId, IReadOnlyList<Guid> positionIds);
}
