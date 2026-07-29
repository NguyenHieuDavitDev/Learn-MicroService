using QaService.Entities;

namespace QaService.Repositories;

public interface IQaRepository
{
    Task<(IReadOnlyList<QaItem> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? askerId = null,
        byte? category = null, byte? status = null, bool? isFeatured = null, bool? isPublic = null);
    Task<IReadOnlyList<QaItem>> SearchAllAsync(
        string? q, Guid? askerId = null, byte? category = null, byte? status = null,
        bool? isFeatured = null, bool? isPublic = null);
    Task<List<QaItem>> GetAllAsync(Guid? askerId = null, byte? category = null, byte? status = null);
    Task<QaItem?> GetByIdAsync(Guid id);
    Task<QaItem> AddAsync(QaItem entity);
    Task UpdateAsync(QaItem entity);
    Task<bool> DeleteAsync(Guid id);
}
