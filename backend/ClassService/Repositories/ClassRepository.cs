using Microsoft.EntityFrameworkCore;
using ClassService.Data;
using ClassService.Entities;
using Shared.Search;

namespace ClassService.Repositories;

public class ClassRepository : IClassRepository
{
    private readonly ClassDbContext _context;

    public ClassRepository(ClassDbContext context) => _context = context;

    public async Task<(IReadOnlyList<ClassRoom> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q)
    {
        var query = ApplySearch(_context.ClassRooms.AsNoTracking().Include(c => c.Enrollments), q)
            .OrderByDescending(c => c.CreatedAt);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<ClassRoom>> SearchAllAsync(string? q) =>
        await ApplySearch(_context.ClassRooms.AsNoTracking().Include(c => c.Enrollments), q)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

    public async Task<IEnumerable<ClassRoom>> GetAllAsync() =>
        await _context.ClassRooms
            .Include(c => c.Enrollments)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

    public async Task<ClassRoom?> GetByIdAsync(int id) =>
        await _context.ClassRooms.FindAsync(id);

    public async Task<ClassRoom?> GetByIdWithEnrollmentsAsync(int id) =>
        await _context.ClassRooms
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<ClassRoom?> GetByClassCodeAsync(string classCode) =>
        await _context.ClassRooms.FirstOrDefaultAsync(c => c.ClassCode == classCode);

    public async Task<ClassRoom> CreateAsync(ClassRoom classRoom)
    {
        _context.ClassRooms.Add(classRoom);
        await _context.SaveChangesAsync();
        return classRoom;
    }

    public async Task<ClassRoom?> UpdateAsync(int id, ClassRoom classRoom)
    {
        var existing = await _context.ClassRooms.FindAsync(id);
        if (existing is null) return null;

        existing.ClassCode = classRoom.ClassCode;
        existing.Name = classRoom.Name;
        existing.Description = classRoom.Description;
        existing.Department = classRoom.Department;
        existing.MaxCapacity = classRoom.MaxCapacity;
        existing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var classRoom = await _context.ClassRooms.FindAsync(id);
        if (classRoom is null) return false;

        _context.ClassRooms.Remove(classRoom);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IsStudentEnrolledAsync(int classId, int studentId) =>
        await _context.ClassEnrollments.AnyAsync(e => e.ClassRoomId == classId && e.StudentId == studentId);

    public async Task<ClassEnrollment?> EnrollStudentAsync(int classId, int studentId)
    {
        var enrollment = new ClassEnrollment { ClassRoomId = classId, StudentId = studentId };
        _context.ClassEnrollments.Add(enrollment);
        await _context.SaveChangesAsync();
        return enrollment;
    }

    public async Task<bool> UnenrollStudentAsync(int classId, int studentId)
    {
        var enrollment = await _context.ClassEnrollments
            .FirstOrDefaultAsync(e => e.ClassRoomId == classId && e.StudentId == studentId);
        if (enrollment is null) return false;

        _context.ClassEnrollments.Remove(enrollment);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<int?> GetClassIdByStudentIdAsync(int studentId) =>
        await _context.ClassEnrollments
            .Where(e => e.StudentId == studentId)
            .Select(e => (int?)e.ClassRoomId)
            .FirstOrDefaultAsync();

    public async Task<int> GetEnrollmentCountAsync(int classId) =>
        await _context.ClassEnrollments.CountAsync(e => e.ClassRoomId == classId);

    private static IQueryable<ClassRoom> ApplySearch(IQueryable<ClassRoom> query, string? q) =>
        query.WhereApproximate(q,
            c => c.ClassCode,
            c => c.Name,
            c => c.Description,
            c => c.Department);
}
