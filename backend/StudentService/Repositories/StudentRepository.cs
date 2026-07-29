using Microsoft.EntityFrameworkCore;
using Shared.Pagination;
using Shared.Search;
using StudentService.Data;
using StudentService.Entities;
using StudentService.Services;

namespace StudentService.Repositories;

public class StudentRepository : IStudentRepository
{
    private readonly StudentDbContext _context;

    public StudentRepository(StudentDbContext context) => _context = context;

    public async Task<(IReadOnlyList<Student> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q)
    {
        var query = ApplySearch(_context.Students.AsNoTracking(), q)
            .OrderByDescending(s => s.CreatedAt);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Student>> SearchAllAsync(string? q) =>
        await ApplySearch(_context.Students.AsNoTracking(), q)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

    public async Task<IEnumerable<Student>> GetAllAsync() =>
        await _context.Students.AsNoTracking().OrderByDescending(s => s.CreatedAt).ToListAsync();

    public async Task<Student?> GetByIdAsync(int id) =>
        await _context.Students.FindAsync(id);

    public async Task<Student?> GetByStudentCodeAsync(string studentCode) =>
        await _context.Students.FirstOrDefaultAsync(s => s.StudentCode == studentCode);

    public async Task<string> GetNextStudentCodeAsync()
    {
        var codes = await _context.Students.Select(s => s.StudentCode).ToListAsync();
        return StudentCodeGenerator.Format(StudentCodeGenerator.GetMaxSequence(codes) + 1);
    }

    public async Task<Student> CreateAsync(Student student)
    {
        _context.Students.Add(student);
        await _context.SaveChangesAsync();
        return student;
    }

    public async Task<Student?> UpdateAsync(int id, Student student)
    {
        var existing = await _context.Students.FindAsync(id);
        if (existing is null) return null;

        existing.StudentCode = student.StudentCode;
        existing.FullName = student.FullName;
        existing.Email = student.Email;
        existing.Phone = student.Phone;
        existing.DateOfBirth = student.DateOfBirth;
        existing.Address = student.Address;
        existing.ClassRoomId = student.ClassRoomId;
        existing.ClassCode = student.ClassCode;
        existing.ClassName = student.ClassName;
        existing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<Student?> UpdateClassAssignmentAsync(int id, int? classRoomId, string? classCode, string? className)
    {
        var existing = await _context.Students.FindAsync(id);
        if (existing is null) return null;

        existing.ClassRoomId = classRoomId;
        existing.ClassCode = classCode;
        existing.ClassName = className;
        existing.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<int> UpdateClassInfoByClassRoomIdAsync(int classRoomId, string classCode, string className) =>
        await _context.Students
            .Where(s => s.ClassRoomId == classRoomId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.ClassCode, classCode)
                .SetProperty(x => x.ClassName, className)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow));

    public async Task<int> ClearClassByClassRoomIdAsync(int classRoomId) =>
        await _context.Students
            .Where(s => s.ClassRoomId == classRoomId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.ClassRoomId, (int?)null)
                .SetProperty(x => x.ClassCode, (string?)null)
                .SetProperty(x => x.ClassName, (string?)null)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow));

    public async Task<bool> DeleteAsync(int id)
    {
        var student = await _context.Students.FindAsync(id);
        if (student is null) return false;

        _context.Students.Remove(student);
        await _context.SaveChangesAsync();
        return true;
    }

    private static IQueryable<Student> ApplySearch(IQueryable<Student> query, string? q) =>
        query.WhereApproximate(q,
            s => s.StudentCode,
            s => s.FullName,
            s => s.Email,
            s => s.Phone,
            s => s.Address,
            s => s.ClassCode,
            s => s.ClassName);
}
