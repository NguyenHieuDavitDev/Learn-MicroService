using ChaptersService.Entities;

namespace ChaptersService.Repositories;

public interface IChapterRepository
{
    Task<(IReadOnlyList<Chapter> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? courseId = null, byte? status = null);
    Task<IReadOnlyList<Chapter>> SearchAllAsync(
        string? q, Guid? courseId = null, byte? status = null);
    Task<List<Chapter>> GetAllAsync(Guid? courseId = null, byte? status = null);
    Task<Chapter?> GetByIdAsync(Guid id);
    Task<Chapter?> GetByCourseAndNumberAsync(Guid courseId, int chapterNumber);
    Task<bool> NumberExistsAsync(Guid courseId, int chapterNumber, Guid? excludeId = null);
    Task<Chapter> AddAsync(Chapter entity);
    Task UpdateAsync(Chapter entity);
    Task<bool> DeleteAsync(Guid id);
}
