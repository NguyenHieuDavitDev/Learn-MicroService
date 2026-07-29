using CertificatesService.Entities;

namespace CertificatesService.Repositories;

public interface ICertificateRepository
{
    Task<(IReadOnlyList<Certificate> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? staffId = null, byte? certificateType = null,
        int? expiringDays = null);
    Task<IReadOnlyList<Certificate>> SearchAllAsync(
        string? q, Guid? staffId = null, byte? certificateType = null,
        int? expiringDays = null);
    Task<List<Certificate>> GetAllAsync(Guid? staffId = null, byte? certificateType = null);
    Task<List<Certificate>> GetExpiringAsync(int withinDays);
    Task<Certificate?> GetByIdAsync(Guid id);
    Task<Certificate?> GetByNumberAsync(string number);
    Task<bool> NumberExistsAsync(string number, Guid? excludeId = null);
    Task<Certificate> AddAsync(Certificate entity);
    Task UpdateAsync(Certificate entity);
    Task<bool> DeleteAsync(Guid id);
}
