using LessonsService.Data;
using LessonsService.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Search;

namespace LessonsService.Repositories;

public class LessonRepository(LessonsDbContext db) : ILessonRepository
{
    public Task<List<Lesson>> GetAllAsync(Guid? chapterId, byte? status) =>
        ApplyFilters(db.Lessons.AsNoTracking(), chapterId, status)
            .OrderBy(x => x.ChapterId).ThenBy(x => x.SortOrder).ThenBy(x => x.LessonNumber)
            .ToListAsync();

    public async Task<(IReadOnlyList<Lesson> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? chapterId, byte? status)
    {
        var query = ApplySearch(
                ApplyFilters(db.Lessons.AsNoTracking(), chapterId, status), q)
            .OrderBy(x => x.ChapterId).ThenBy(x => x.SortOrder).ThenBy(x => x.LessonNumber);
        var total = await query.CountAsync();
        return (await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(), total);
    }

    public async Task<IReadOnlyList<Lesson>> SearchAllAsync(
        string? q, Guid? chapterId, byte? status) =>
        await ApplySearch(ApplyFilters(db.Lessons.AsNoTracking(), chapterId, status), q)
            .OrderBy(x => x.ChapterId).ThenBy(x => x.SortOrder).ThenBy(x => x.LessonNumber)
            .ToListAsync();

    public Task<Lesson?> GetByIdAsync(Guid id) =>
        db.Lessons.FirstOrDefaultAsync(x => x.Id == id);

    public Task<Lesson?> GetByChapterAndNumberAsync(Guid chapterId, int lessonNumber) =>
        db.Lessons.FirstOrDefaultAsync(x =>
            x.ChapterId == chapterId && x.LessonNumber == lessonNumber);

    public Task<bool> NumberExistsAsync(Guid chapterId, int lessonNumber, Guid? excludeId = null) =>
        db.Lessons.AnyAsync(x => x.ChapterId == chapterId
            && x.LessonNumber == lessonNumber
            && (!excludeId.HasValue || x.Id != excludeId));

    public async Task<Lesson> AddAsync(Lesson entity)
    {
        db.Lessons.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(Lesson entity)
    {
        db.Lessons.Update(entity);
        await db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await db.Lessons.FindAsync(id);
        if (entity is null) return false;
        db.Lessons.Remove(entity);
        await db.SaveChangesAsync();
        return true;
    }

    private static IQueryable<Lesson> ApplyFilters(
        IQueryable<Lesson> query, Guid? chapterId, byte? status)
    {
        if (chapterId.HasValue) query = query.Where(x => x.ChapterId == chapterId.Value);
        if (status.HasValue) query = query.Where(x => (byte)x.Status == status.Value);
        return query;
    }

    private static IQueryable<Lesson> ApplySearch(IQueryable<Lesson> query, string? q) =>
        query.WhereApproximate(q, x => x.Title, x => x.Summary, x => x.Content, x => x.Note);
}
