using TypesService.Entities;

namespace TypesService.Repositories;

public interface ITypeRepository
{
    Task<(IReadOnlyList<CatalogType> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q);
    Task<IReadOnlyList<CatalogType>> SearchAllAsync(string? q);
    Task<List<CatalogType>> GetAllAsync();
    Task<CatalogType?> GetByIdAsync(Guid id);
    Task<CatalogType?> GetByNameAsync(string name);
    Task<bool> NameExistsAsync(string name, Guid? excludeId = null);
    Task<CatalogType> AddAsync(CatalogType type);
    Task UpdateAsync(CatalogType type);
    Task<bool> DeleteAsync(Guid id);
    Task<int> CountAsync();
}
