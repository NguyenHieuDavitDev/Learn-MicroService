using LessonsService.Entities;

namespace LessonsService.Repositories;

public interface ILessonRepository
{
    Task<(IReadOnlyList<Lesson> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? chapterId, byte? status);
    Task<IReadOnlyList<Lesson>> SearchAllAsync(string? q, Guid? chapterId, byte? status);
    Task<List<Lesson>> GetAllAsync(Guid? chapterId, byte? status);
    Task<Lesson?> GetByIdAsync(Guid id);
    Task<Lesson?> GetByChapterAndNumberAsync(Guid chapterId, int lessonNumber);
    Task<bool> NumberExistsAsync(Guid chapterId, int lessonNumber, Guid? excludeId = null);
    Task<Lesson> AddAsync(Lesson entity);
    Task UpdateAsync(Lesson entity);
    Task<bool> DeleteAsync(Guid id);
}
