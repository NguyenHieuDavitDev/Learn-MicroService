using ContractsService.Entities;

namespace ContractsService.Repositories;

public interface IContractRepository
{
    Task<(IReadOnlyList<Contract> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q,
        byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null,
        int? expiringDays = null);
    Task<IReadOnlyList<Contract>> SearchAllAsync(
        string? q, byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null,
        int? expiringDays = null);
    Task<List<Contract>> GetAllAsync(byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null);
    Task<List<Contract>> GetExpiringAsync(int withinDays);
    Task<Contract?> GetByIdAsync(Guid id);
    Task<Contract?> GetByCodeAsync(string code);
    Task<bool> CodeExistsAsync(string code, Guid? excludeId = null);
    Task<Contract> AddAsync(Contract contract);
    Task UpdateAsync(Contract contract);
    Task UpdateRangeAsync(IEnumerable<Contract> contracts);
    Task<int> MarkExpiredAsync(DateOnly today);
    Task<bool> DeleteAsync(Guid id);
}
