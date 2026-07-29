using PositionsService.Entities;

namespace PositionsService.Repositories;

public interface IPositionRepository
{
    Task<(IReadOnlyList<Position> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q);
    Task<IReadOnlyList<Position>> SearchAllAsync(string? q);
    Task<List<Position>> GetAllAsync();
    Task<Position?> GetByIdAsync(Guid id);
    Task<Position?> GetByCodeAsync(string code);
    Task<List<Position>> GetByIdsAsync(IEnumerable<Guid> ids);
    Task<List<Position>> GetByCodesAsync(IEnumerable<string> codes);
    Task<bool> CodeExistsAsync(string code, Guid? excludeId = null);
    Task<Position> AddAsync(Position position);
    Task UpdateAsync(Position position);
    Task SetPermissionsAsync(Guid positionId, IReadOnlyList<Guid> permissionIds);
    Task<Dictionary<Guid, List<Guid>>> GetPermissionIdsByPositionIdsAsync(IEnumerable<Guid> positionIds);
    Task<bool> DeleteAsync(Guid id);
    Task<int> CountAsync();
}
