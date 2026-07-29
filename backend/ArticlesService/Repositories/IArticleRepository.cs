using ArticlesService.Entities;

namespace ArticlesService.Repositories;

public interface IArticleRepository
{
    Task<(IReadOnlyList<Article> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? authorId = null,
        byte? category = null, byte? status = null, bool? isFeatured = null);
    Task<IReadOnlyList<Article>> SearchAllAsync(
        string? q, Guid? authorId = null, byte? category = null,
        byte? status = null, bool? isFeatured = null);
    Task<List<Article>> GetAllAsync(
        Guid? authorId = null, byte? category = null, byte? status = null);
    Task<Article?> GetByIdAsync(Guid id);
    Task<Article?> GetBySlugAsync(string slug);
    Task<bool> SlugExistsAsync(string slug, Guid? excludeId = null);
    Task<Article> AddAsync(Article entity);
    Task UpdateAsync(Article entity);
    Task<bool> DeleteAsync(Guid id);
}
