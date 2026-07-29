using Microsoft.EntityFrameworkCore;
using ChaptersService.Data;
using ChaptersService.Entities;
using Shared.Search;

namespace ChaptersService.Repositories;

public class ChapterRepository : IChapterRepository
{
    private readonly ChaptersDbContext _db;

    public ChapterRepository(ChaptersDbContext db) => _db = db;

    public Task<List<Chapter>> GetAllAsync(Guid? courseId = null, byte? status = null) =>
        ApplyFilters(_db.Chapters.AsNoTracking(), courseId, status)
            .OrderBy(x => x.CourseId)
            .ThenBy(x => x.SortOrder)
            .ThenBy(x => x.ChapterNumber)
            .ToListAsync();

    public async Task<(IReadOnlyList<Chapter> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? courseId = null, byte? status = null)
    {
        var query = ApplySearch(
                ApplyFilters(_db.Chapters.AsNoTracking(), courseId, status), q)
            .OrderBy(x => x.CourseId)
            .ThenBy(x => x.SortOrder)
            .ThenBy(x => x.ChapterNumber);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Chapter>> SearchAllAsync(
        string? q, Guid? courseId = null, byte? status = null) =>
        await ApplySearch(
                ApplyFilters(_db.Chapters.AsNoTracking(), courseId, status), q)
            .OrderBy(x => x.CourseId)
            .ThenBy(x => x.SortOrder)
            .ThenBy(x => x.ChapterNumber)
            .ToListAsync();

    public Task<Chapter?> GetByIdAsync(Guid id) =>
        _db.Chapters.FirstOrDefaultAsync(x => x.Id == id);

    public Task<Chapter?> GetByCourseAndNumberAsync(Guid courseId, int chapterNumber) =>
        _db.Chapters.FirstOrDefaultAsync(x =>
            x.CourseId == courseId && x.ChapterNumber == chapterNumber);

    public Task<bool> NumberExistsAsync(Guid courseId, int chapterNumber, Guid? excludeId = null) =>
        _db.Chapters.AnyAsync(x =>
            x.CourseId == courseId
            && x.ChapterNumber == chapterNumber
            && (!excludeId.HasValue || x.Id != excludeId));

    public async Task<Chapter> AddAsync(Chapter entity)
    {
        _db.Chapters.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(Chapter entity)
    {
        _db.Chapters.Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _db.Chapters.FindAsync(id);
        if (entity is null) return false;
        _db.Chapters.Remove(entity);
        await _db.SaveChangesAsync();
        return true;
    }

    private static IQueryable<Chapter> ApplyFilters(
        IQueryable<Chapter> query, Guid? courseId, byte? status)
    {
        if (courseId.HasValue)
            query = query.Where(x => x.CourseId == courseId.Value);
        if (status.HasValue)
            query = query.Where(x => (byte)x.Status == status.Value);
        return query;
    }

    private static IQueryable<Chapter> ApplySearch(IQueryable<Chapter> query, string? q) =>
        query.WhereApproximate(q,
            x => x.Title,
            x => x.Summary,
            x => x.Note);
}
