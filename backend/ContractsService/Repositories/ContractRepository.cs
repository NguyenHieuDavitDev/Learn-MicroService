using Microsoft.EntityFrameworkCore;
using ContractsService.Data;
using ContractsService.Entities;
using Shared.Search;

namespace ContractsService.Repositories;

public class ContractRepository : IContractRepository
{
    private readonly ContractsDbContext _db;

    public ContractRepository(ContractsDbContext db) => _db = db;

    public Task<List<Contract>> GetAllAsync(
        byte? status = null,
        Guid? typeItemId = null,
        Guid? userId = null,
        bool? unassignedOnly = null) =>
        ApplyFilters(_db.Contracts.AsNoTracking(), status, typeItemId, userId, unassignedOnly)
            .OrderByDescending(c => c.StartDate)
            .ThenBy(c => c.ContractCode)
            .ToListAsync();

    public async Task<(IReadOnlyList<Contract> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q,
        byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null,
        int? expiringDays = null)
    {
        var query = ApplySearch(
                ApplyFilters(_db.Contracts.AsNoTracking(), status, typeItemId, userId, unassignedOnly, expiringDays), q)
            .OrderByDescending(c => c.StartDate)
            .ThenBy(c => c.ContractCode);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Contract>> SearchAllAsync(
        string? q, byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null,
        int? expiringDays = null) =>
        await ApplySearch(
                ApplyFilters(_db.Contracts.AsNoTracking(), status, typeItemId, userId, unassignedOnly, expiringDays), q)
            .OrderByDescending(c => c.StartDate)
            .ThenBy(c => c.ContractCode)
            .ToListAsync();

    public Task<Contract?> GetByCodeAsync(string code) =>
        _db.Contracts.FirstOrDefaultAsync(c => c.ContractCode == code);

    public Task<List<Contract>> GetExpiringAsync(int withinDays)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var until = today.AddDays(withinDays);
        return _db.Contracts.AsNoTracking()
            .Where(c => c.Status == ContractStatus.Active
                        && c.EndDate != null
                        && c.EndDate >= today
                        && c.EndDate <= until)
            .OrderBy(c => c.EndDate)
            .ToListAsync();
    }

    public Task<Contract?> GetByIdAsync(Guid id) =>
        _db.Contracts.FirstOrDefaultAsync(c => c.Id == id);

    public Task<bool> CodeExistsAsync(string code, Guid? excludeId = null) =>
        _db.Contracts.AnyAsync(c => c.ContractCode == code && (!excludeId.HasValue || c.Id != excludeId));

    public async Task<Contract> AddAsync(Contract contract)
    {
        _db.Contracts.Add(contract);
        await _db.SaveChangesAsync();
        return contract;
    }

    public async Task UpdateAsync(Contract contract)
    {
        _db.Contracts.Update(contract);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateRangeAsync(IEnumerable<Contract> contracts)
    {
        _db.Contracts.UpdateRange(contracts);
        await _db.SaveChangesAsync();
    }

    public async Task<int> MarkExpiredAsync(DateOnly today)
    {
        var expired = await _db.Contracts
            .Where(c => c.Status == ContractStatus.Active
                        && c.EndDate != null
                        && c.EndDate < today)
            .ToListAsync();

        if (expired.Count == 0) return 0;

        var now = DateTime.UtcNow;
        foreach (var c in expired)
        {
            c.Status = ContractStatus.Expired;
            c.UpdatedAt = now;
        }

        await _db.SaveChangesAsync();
        return expired.Count;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var contract = await _db.Contracts.FindAsync(id);
        if (contract is null) return false;
        _db.Contracts.Remove(contract);
        await _db.SaveChangesAsync();
        return true;
    }

    private static IQueryable<Contract> ApplyFilters(
        IQueryable<Contract> query,
        byte? status,
        Guid? typeItemId,
        Guid? userId,
        bool? unassignedOnly,
        int? expiringDays = null)
    {
        if (status.HasValue)
            query = query.Where(c => (byte)c.Status == status.Value);
        if (typeItemId.HasValue)
            query = query.Where(c => c.TypeItemId == typeItemId.Value);
        if (userId.HasValue)
            query = query.Where(c => c.UserId == userId.Value);
        if (unassignedOnly == true)
            query = query.Where(c => c.UserId == null);
        if (expiringDays.HasValue)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var until = today.AddDays(expiringDays.Value);
            query = query.Where(c => c.Status == ContractStatus.Active
                                    && c.EndDate != null
                                    && c.EndDate >= today
                                    && c.EndDate <= until);
        }
        return query;
    }

    private static IQueryable<Contract> ApplySearch(IQueryable<Contract> query, string? q) =>
        query.WhereApproximate(q, c => c.ContractCode, c => c.Notes);
}
