using Microsoft.EntityFrameworkCore;
using InsuranceService.Data;
using InsuranceService.Entities;
using Shared.Search;

namespace InsuranceService.Repositories;

public class InsuranceRepository : IInsuranceRepository
{
    private readonly InsuranceDbContext _db;

    public InsuranceRepository(InsuranceDbContext db) => _db = db;

    public Task<List<InsuranceInfo>> GetAllAsync(
        Guid? staffId = null, byte? insuranceType = null, byte? status = null) =>
        ApplyFilters(_db.InsuranceInfos.AsNoTracking(), staffId, insuranceType, status)
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.InsuranceNumber)
            .ToListAsync();

    public async Task<(IReadOnlyList<InsuranceInfo> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? staffId = null, byte? insuranceType = null, byte? status = null,
        int? expiringDays = null)
    {
        var query = ApplySearch(
                ApplyFilters(_db.InsuranceInfos.AsNoTracking(), staffId, insuranceType, status, expiringDays), q)
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.InsuranceNumber);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<InsuranceInfo>> SearchAllAsync(
        string? q, Guid? staffId = null, byte? insuranceType = null, byte? status = null,
        int? expiringDays = null) =>
        await ApplySearch(
                ApplyFilters(_db.InsuranceInfos.AsNoTracking(), staffId, insuranceType, status, expiringDays), q)
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.InsuranceNumber)
            .ToListAsync();

    public Task<InsuranceInfo?> GetByNumberAsync(string number) =>
        _db.InsuranceInfos.FirstOrDefaultAsync(x => x.InsuranceNumber == number);

    public Task<List<InsuranceInfo>> GetExpiringAsync(int withinDays)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var until = today.AddDays(withinDays);
        return _db.InsuranceInfos.AsNoTracking()
            .Where(x => x.Status == InsuranceStatus.Active
                        && x.EndDate != null
                        && x.EndDate >= today
                        && x.EndDate <= until)
            .OrderBy(x => x.EndDate)
            .ToListAsync();
    }

    public Task<InsuranceInfo?> GetByIdAsync(Guid id) =>
        _db.InsuranceInfos.FirstOrDefaultAsync(x => x.Id == id);

    public Task<bool> NumberExistsAsync(string number, Guid? excludeId = null) =>
        _db.InsuranceInfos.AnyAsync(x =>
            x.InsuranceNumber == number && (!excludeId.HasValue || x.Id != excludeId));

    public async Task<InsuranceInfo> AddAsync(InsuranceInfo entity)
    {
        _db.InsuranceInfos.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(InsuranceInfo entity)
    {
        _db.InsuranceInfos.Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task<int> MarkExpiredAsync(DateOnly today)
    {
        var expired = await _db.InsuranceInfos
            .Where(x => x.Status == InsuranceStatus.Active
                        && x.EndDate != null
                        && x.EndDate < today)
            .ToListAsync();

        if (expired.Count == 0) return 0;

        var now = DateTime.UtcNow;
        foreach (var x in expired)
        {
            x.Status = InsuranceStatus.Expired;
            x.UpdatedAt = now;
        }

        await _db.SaveChangesAsync();
        return expired.Count;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _db.InsuranceInfos.FindAsync(id);
        if (entity is null) return false;
        _db.InsuranceInfos.Remove(entity);
        await _db.SaveChangesAsync();
        return true;
    }

    private static IQueryable<InsuranceInfo> ApplyFilters(
        IQueryable<InsuranceInfo> query, Guid? staffId, byte? insuranceType, byte? status,
        int? expiringDays = null)
    {
        if (staffId.HasValue)
            query = query.Where(x => x.StaffId == staffId.Value);
        if (insuranceType.HasValue)
            query = query.Where(x => (byte)x.InsuranceType == insuranceType.Value);
        if (status.HasValue)
            query = query.Where(x => (byte)x.Status == status.Value);
        if (expiringDays.HasValue)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var until = today.AddDays(expiringDays.Value);
            query = query.Where(x => x.Status == InsuranceStatus.Active
                                    && x.EndDate != null
                                    && x.EndDate >= today
                                    && x.EndDate <= until);
        }
        return query;
    }

    private static IQueryable<InsuranceInfo> ApplySearch(IQueryable<InsuranceInfo> query, string? q) =>
        query.WhereApproximate(q, x => x.InsuranceNumber, x => x.Provider);
}
