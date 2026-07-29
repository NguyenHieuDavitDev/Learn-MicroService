using DepartmentsService.Data;
using DepartmentsService.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Search;

namespace DepartmentsService.Repositories;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly DepartmentsDbContext _db;

    public DepartmentRepository(DepartmentsDbContext db) => _db = db;

    public async Task<(IReadOnlyList<Department> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? q)
    {
        var query = ApplySearch(_db.Departments.AsNoTracking(), q).OrderBy(d => d.Name);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Department>> SearchAllAsync(string? q) =>
        await ApplySearch(_db.Departments.AsNoTracking(), q).OrderBy(d => d.Name).ToListAsync();

    public Task<List<Department>> GetAllAsync() =>
        _db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .ToListAsync();

    public Task<Department?> GetByIdAsync(Guid id) =>
        _db.Departments.FirstOrDefaultAsync(d => d.Id == id);

    public Task<Department?> GetByCodeAsync(string code) =>
        _db.Departments.FirstOrDefaultAsync(d => d.Code == code);

    public Task<bool> CodeExistsAsync(string code, Guid? excludeId = null) =>
        _db.Departments.AnyAsync(d => d.Code == code && (!excludeId.HasValue || d.Id != excludeId));

    public Task<bool> ExistsAsync(Guid id) =>
        _db.Departments.AnyAsync(d => d.Id == id);

    public Task<int> CountChildrenAsync(Guid parentId) =>
        _db.Departments.CountAsync(d => d.ParentId == parentId);

    public async Task<Department> AddAsync(Department department)
    {
        _db.Departments.Add(department);
        await _db.SaveChangesAsync();
        return department;
    }

    public async Task UpdateAsync(Department department)
    {
        _db.Departments.Update(department);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var department = await _db.Departments.FindAsync(id);
        if (department is null) return false;
        _db.Departments.Remove(department);
        await _db.SaveChangesAsync();
        return true;
    }

    public Task<int> CountAsync() => _db.Departments.CountAsync();

    private static IQueryable<Department> ApplySearch(IQueryable<Department> query, string? q) =>
        query.WhereApproximate(q, d => d.Code, d => d.Name, d => d.Phone, d => d.Location);
}
