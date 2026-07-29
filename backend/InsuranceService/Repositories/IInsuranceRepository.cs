using InsuranceService.Entities;

namespace InsuranceService.Repositories;

public interface IInsuranceRepository
{
    Task<(IReadOnlyList<InsuranceInfo> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? staffId = null, byte? insuranceType = null, byte? status = null,
        int? expiringDays = null);
    Task<IReadOnlyList<InsuranceInfo>> SearchAllAsync(
        string? q, Guid? staffId = null, byte? insuranceType = null, byte? status = null,
        int? expiringDays = null);
    Task<List<InsuranceInfo>> GetAllAsync(Guid? staffId = null, byte? insuranceType = null, byte? status = null);
    Task<List<InsuranceInfo>> GetExpiringAsync(int withinDays);
    Task<InsuranceInfo?> GetByIdAsync(Guid id);
    Task<InsuranceInfo?> GetByNumberAsync(string number);
    Task<bool> NumberExistsAsync(string number, Guid? excludeId = null);
    Task<InsuranceInfo> AddAsync(InsuranceInfo entity);
    Task UpdateAsync(InsuranceInfo entity);
    Task<int> MarkExpiredAsync(DateOnly today);
    Task<bool> DeleteAsync(Guid id);
}
