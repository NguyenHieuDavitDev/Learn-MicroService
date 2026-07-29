using Microsoft.EntityFrameworkCore;
using CoursesService.Data;
using CoursesService.Entities;
using Shared.Search;

namespace CoursesService.Repositories;

public class CourseRepository : ICourseRepository
{
    private readonly CoursesDbContext _db;

    public CourseRepository(CoursesDbContext db) => _db = db;

    public Task<List<Course>> GetAllAsync(Guid? staffId = null, byte? courseType = null, byte? status = null) =>
        ApplyFilters(_db.Courses.AsNoTracking(), staffId, courseType, status)
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.CourseName)
            .ToListAsync();

    public async Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? staffId = null,
        byte? courseType = null, byte? status = null)
    {
        var query = ApplySearch(
                ApplyFilters(_db.Courses.AsNoTracking(), staffId, courseType, status), q)
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.CourseName);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Course>> SearchAllAsync(
        string? q, Guid? staffId = null, byte? courseType = null, byte? status = null) =>
        await ApplySearch(
                ApplyFilters(_db.Courses.AsNoTracking(), staffId, courseType, status), q)
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.CourseName)
            .ToListAsync();

    public Task<Course?> GetByIdAsync(Guid id) =>
        _db.Courses.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<Course> AddAsync(Course entity)
    {
        _db.Courses.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(Course entity)
    {
        _db.Courses.Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _db.Courses.FindAsync(id);
        if (entity is null) return false;
        _db.Courses.Remove(entity);
        await _db.SaveChangesAsync();
        return true;
    }

    private static IQueryable<Course> ApplyFilters(
        IQueryable<Course> query, Guid? staffId, byte? courseType, byte? status)
    {
        if (staffId.HasValue)
            query = query.Where(x => x.StaffId == staffId.Value);
        if (courseType.HasValue)
            query = query.Where(x => (byte)x.CourseType == courseType.Value);
        if (status.HasValue)
            query = query.Where(x => (byte)x.Status == status.Value);
        return query;
    }

    private static IQueryable<Course> ApplySearch(IQueryable<Course> query, string? q) =>
        query.WhereApproximate(q,
            x => x.CourseName,
            x => x.TrainingProvider,
            x => x.Location);
}
