using Microsoft.EntityFrameworkCore;
using CertificatesService.Data;
using CertificatesService.Entities;
using Shared.Search;

namespace CertificatesService.Repositories;

public class CertificateRepository : ICertificateRepository
{
    private readonly CertificatesDbContext _db;

    public CertificateRepository(CertificatesDbContext db) => _db = db;

    public Task<List<Certificate>> GetAllAsync(Guid? staffId = null, byte? certificateType = null) =>
        ApplyFilters(_db.Certificates.AsNoTracking(), staffId, certificateType)
            .OrderByDescending(x => x.IssuedDate)
            .ThenBy(x => x.CertificateName)
            .ToListAsync();

    public async Task<(IReadOnlyList<Certificate> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? q, Guid? staffId = null, byte? certificateType = null,
        int? expiringDays = null)
    {
        var query = ApplySearch(
                ApplyFilters(_db.Certificates.AsNoTracking(), staffId, certificateType, expiringDays), q)
            .OrderByDescending(x => x.IssuedDate)
            .ThenBy(x => x.CertificateName);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<IReadOnlyList<Certificate>> SearchAllAsync(
        string? q, Guid? staffId = null, byte? certificateType = null,
        int? expiringDays = null) =>
        await ApplySearch(
                ApplyFilters(_db.Certificates.AsNoTracking(), staffId, certificateType, expiringDays), q)
            .OrderByDescending(x => x.IssuedDate)
            .ThenBy(x => x.CertificateName)
            .ToListAsync();

    public Task<Certificate?> GetByNumberAsync(string number) =>
        _db.Certificates.FirstOrDefaultAsync(x => x.CertificateNumber == number);

    public Task<List<Certificate>> GetExpiringAsync(int withinDays)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var until = today.AddDays(withinDays);
        return _db.Certificates.AsNoTracking()
            .Where(x => x.ExpiryDate != null
                        && x.ExpiryDate >= today
                        && x.ExpiryDate <= until)
            .OrderBy(x => x.ExpiryDate)
            .ToListAsync();
    }

    public Task<Certificate?> GetByIdAsync(Guid id) =>
        _db.Certificates.FirstOrDefaultAsync(x => x.Id == id);

    public Task<bool> NumberExistsAsync(string number, Guid? excludeId = null) =>
        _db.Certificates.AnyAsync(x =>
            x.CertificateNumber == number && (!excludeId.HasValue || x.Id != excludeId));

    public async Task<Certificate> AddAsync(Certificate entity)
    {
        _db.Certificates.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(Certificate entity)
    {
        _db.Certificates.Update(entity);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _db.Certificates.FindAsync(id);
        if (entity is null) return false;
        _db.Certificates.Remove(entity);
        await _db.SaveChangesAsync();
        return true;
    }

    private static IQueryable<Certificate> ApplyFilters(
        IQueryable<Certificate> query, Guid? staffId, byte? certificateType,
        int? expiringDays = null)
    {
        if (staffId.HasValue)
            query = query.Where(x => x.StaffId == staffId.Value);
        if (certificateType.HasValue)
            query = query.Where(x => (byte)x.CertificateType == certificateType.Value);
        if (expiringDays.HasValue)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var until = today.AddDays(expiringDays.Value);
            query = query.Where(x => x.ExpiryDate != null
                                    && x.ExpiryDate >= today
                                    && x.ExpiryDate <= until);
        }
        return query;
    }

    private static IQueryable<Certificate> ApplySearch(IQueryable<Certificate> query, string? q) =>
        query.WhereApproximate(q,
            x => x.CertificateName,
            x => x.CertificateNumber,
            x => x.IssuedBy);
}
