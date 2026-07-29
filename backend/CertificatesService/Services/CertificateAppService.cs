using CertificatesService.Dto;
using CertificatesService.Entities;
using CertificatesService.Messaging;
using CertificatesService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace CertificatesService.Services;

public interface ICertificateAppService
{
    Task<List<CertificateDto>> GetAllAsync(Guid? staffId = null, byte? certificateType = null);
    Task<PagedResultDto<CertificateDto>> GetPagedAsync(
        PagedQuery query, Guid? staffId = null, byte? certificateType = null,
        int? expiringDays = null);
    Task<byte[]> ExportAsync(string? q, TabularFormat format, Guid? staffId = null, byte? certificateType = null,
        int? expiringDays = null);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<List<CertificateDto>> GetExpiringAsync(int withinDays = 30);
    Task<(CertificateDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(CertificateDto? Result, string? Error)> CreateAsync(CreateCertificateDto dto);
    Task<(CertificateDto? Result, string? Error)> UpdateAsync(Guid id, UpdateCertificateDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}

public class CertificateAppService : ICertificateAppService
{
    public static readonly string[] ImportHeaders =
    [
        "StaffUsername", "CertificateName", "CertificateNumber", "CertificateType",
        "IssuedBy", "IssuedDate", "ExpiryDate", "FileUrl"
    ];

    private const int ExpiringSoonDays = 30;

    private readonly ICertificateRepository _certificates;
    private readonly IUsersApiClient _users;

    public CertificateAppService(ICertificateRepository certificates, IUsersApiClient users)
    {
        _certificates = certificates;
        _users = users;
    }

    public async Task<List<CertificateDto>> GetAllAsync(Guid? staffId = null, byte? certificateType = null)
    {
        var list = await _certificates.GetAllAsync(staffId, certificateType);
        return await MapListAsync(list);
    }

    public async Task<PagedResultDto<CertificateDto>> GetPagedAsync(
        PagedQuery query, Guid? staffId = null, byte? certificateType = null,
        int? expiringDays = null)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _certificates.GetPagedAsync(
            page, pageSize, q, staffId, certificateType, expiringDays);
        var dtos = await MapListAsync(items.ToList());
        return PagedResultDto<CertificateDto>.From(
            PagedResult<CertificateDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(
        string? q, TabularFormat format, Guid? staffId = null, byte? certificateType = null,
        int? expiringDays = null)
    {
        var list = await _certificates.SearchAllAsync(q, staffId, certificateType, expiringDays);
        var users = await _users.GetAllAsync();
        var userById = users.ToDictionary(u => u.Id);
        var rows = list.Select(x =>
        {
            var username = userById.TryGetValue(x.StaffId, out var u) ? u.Username : null;
            return (IReadOnlyList<string?>)
            [
                username,
                x.CertificateName,
                x.CertificateNumber,
                ((byte)x.CertificateType).ToString(),
                x.IssuedBy,
                x.IssuedDate.ToString("yyyy-MM-dd"),
                x.ExpiryDate?.ToString("yyyy-MM-dd"),
                x.FileUrl,
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "Certificates");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Certificates"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Certificates");
        var created = 0;
        var updated = 0;
        var skipped = 0;
        var errors = new List<ImportRowError>();

        for (var i = 0; i < rows.Count; i++)
        {
            var rowNumber = i + 2;
            var row = rows[i];
            try
            {
                if (!TabularIO.TryGetRequired(row, "StaffUsername", out var staffUsername, out var err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "CertificateName", out var name, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "CertificateNumber", out var number, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "IssuedDate", out var issuedRaw, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!DateOnly.TryParse(issuedRaw, out var issuedDate))
                {
                    errors.Add(new ImportRowError(rowNumber, "IssuedDate không hợp lệ"));
                    continue;
                }

                var user = await _users.GetByUsernameAsync(staffUsername);
                if (user is null)
                {
                    errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy nhân viên '{staffUsername}'"));
                    continue;
                }

                var certType = ParseByte(TabularIO.Get(row, "CertificateType"), (byte)CertificateType.Other);
                var issuedBy = TabularIO.Get(row, "IssuedBy");
                var fileUrl = TabularIO.Get(row, "FileUrl");

                DateOnly? expiryDate = null;
                var expiryRaw = TabularIO.Get(row, "ExpiryDate");
                if (!string.IsNullOrWhiteSpace(expiryRaw))
                {
                    if (!DateOnly.TryParse(expiryRaw, out var parsedExpiry))
                    {
                        errors.Add(new ImportRowError(rowNumber, "ExpiryDate không hợp lệ"));
                        continue;
                    }
                    expiryDate = parsedExpiry;
                }

                var normalized = number.Trim().ToUpperInvariant();
                var existing = await _certificates.GetByNumberAsync(normalized);
                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateCertificateDto(
                        user.Id, name, normalized, certType, issuedBy, issuedDate, expiryDate, fileUrl));
                    if (error is not null) { errors.Add(new ImportRowError(rowNumber, error)); continue; }
                    created++;
                    _ = result;
                }
                else
                {
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateCertificateDto(
                        user.Id, name, normalized, certType, issuedBy, issuedDate, expiryDate, fileUrl));
                    if (error is not null) { errors.Add(new ImportRowError(rowNumber, error)); continue; }
                    updated++;
                    _ = result;
                }
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError(rowNumber, ex.Message));
                skipped++;
            }
        }

        return new ImportResult(created, updated, skipped, errors);
    }

    public async Task<List<CertificateDto>> GetExpiringAsync(int withinDays = 30)
    {
        var days = Math.Clamp(withinDays, 1, 365);
        var list = await _certificates.GetExpiringAsync(days);
        return await MapListAsync(list);
    }

    public async Task<(CertificateDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var entity = await _certificates.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy chứng chỉ");
        return (await MapOneAsync(entity), null);
    }

    public async Task<(CertificateDto? Result, string? Error)> CreateAsync(CreateCertificateDto dto)
    {
        var (name, number, issuedBy, fileUrl, type, error) = await ValidateAsync(
            dto.StaffId, dto.CertificateName, dto.CertificateNumber, dto.CertificateType,
            dto.IssuedBy, dto.IssuedDate, dto.ExpiryDate, dto.FileUrl, excludeId: null);
        if (error is not null) return (null, error);

        var entity = new Certificate
        {
            Id = Guid.NewGuid(),
            StaffId = dto.StaffId,
            CertificateName = name!,
            CertificateNumber = number!,
            CertificateType = type,
            IssuedBy = issuedBy!,
            IssuedDate = dto.IssuedDate,
            ExpiryDate = dto.ExpiryDate,
            FileUrl = fileUrl,
            CreatedAt = DateTime.UtcNow,
        };

        await _certificates.AddAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(CertificateDto? Result, string? Error)> UpdateAsync(Guid id, UpdateCertificateDto dto)
    {
        var entity = await _certificates.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy chứng chỉ");

        var (name, number, issuedBy, fileUrl, type, error) = await ValidateAsync(
            dto.StaffId, dto.CertificateName, dto.CertificateNumber, dto.CertificateType,
            dto.IssuedBy, dto.IssuedDate, dto.ExpiryDate, dto.FileUrl, excludeId: id);
        if (error is not null) return (null, error);

        entity.StaffId = dto.StaffId;
        entity.CertificateName = name!;
        entity.CertificateNumber = number!;
        entity.CertificateType = type;
        entity.IssuedBy = issuedBy!;
        entity.IssuedDate = dto.IssuedDate;
        entity.ExpiryDate = dto.ExpiryDate;
        entity.FileUrl = fileUrl;

        await _certificates.UpdateAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await _certificates.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy chứng chỉ");
    }

    private async Task<(string? Name, string? Number, string? IssuedBy, string? FileUrl, CertificateType Type, string? Error)> ValidateAsync(
        Guid staffId,
        string certificateName,
        string certificateNumber,
        byte certificateType,
        string? issuedBy,
        DateOnly issuedDate,
        DateOnly? expiryDate,
        string? fileUrl,
        Guid? excludeId)
    {
        if (staffId == Guid.Empty)
            return (null, null, null, null, default, "Nhân viên không hợp lệ");
        if (await _users.GetByIdAsync(staffId) is null)
            return (null, null, null, null, default, "Không tìm thấy nhân viên (StaffId)");

        var name = (certificateName ?? "").Trim();
        if (name.Length is 0 or > 150)
            return (null, null, null, null, default, "Tên chứng chỉ không hợp lệ (1–150 ký tự)");

        var number = NormalizeNumber(certificateNumber);
        if (number is null)
            return (null, null, null, null, default, "Số hiệu không hợp lệ (tối đa 50 ký tự)");
        if (await _certificates.NumberExistsAsync(number, excludeId))
            return (null, null, null, null, default, "Số hiệu chứng chỉ đã tồn tại");

        if (!CertificateLabels.IsValidType(certificateType))
            return (null, null, null, null, default, "Loại chứng chỉ không hợp lệ (1–5)");

        if (expiryDate is not null && expiryDate < issuedDate)
            return (null, null, null, null, default, "Ngày hết hạn phải sau hoặc bằng ngày cấp");

        var issuer = (issuedBy ?? "").Trim();
        if (issuer.Length > 150)
            return (null, null, null, null, default, "Đơn vị cấp tối đa 150 ký tự");

        var url = string.IsNullOrWhiteSpace(fileUrl) ? null : fileUrl.Trim();
        if (url is { Length: > 255 })
            return (null, null, null, null, default, "URL file scan tối đa 255 ký tự");

        return (name, number, issuer, url, (CertificateType)certificateType, null);
    }

    private async Task<List<CertificateDto>> MapListAsync(List<Certificate> list)
    {
        var names = await _users.GetNameMapAsync();
        return list.Select(x => ToDto(x, names.GetValueOrDefault(x.StaffId))).ToList();
    }

    private async Task<CertificateDto> MapOneAsync(Certificate x)
    {
        var user = await _users.GetByIdAsync(x.StaffId);
        return ToDto(x, user?.FullName);
    }

    private static string? NormalizeNumber(string? number)
    {
        if (string.IsNullOrWhiteSpace(number)) return null;
        var normalized = number.Trim().ToUpperInvariant();
        return normalized.Length <= 50 ? normalized : null;
    }

    private static CertificateDto ToDto(Certificate x, string? staffName)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        int? daysUntilExpiry = x.ExpiryDate is null ? null : x.ExpiryDate.Value.DayNumber - today.DayNumber;
        var isExpired = daysUntilExpiry is < 0;
        var isExpiringSoon = !isExpired
            && daysUntilExpiry is >= 0 and <= ExpiringSoonDays;

        return new CertificateDto(
            x.Id,
            x.StaffId,
            staffName,
            x.CertificateName,
            x.CertificateNumber,
            (byte)x.CertificateType,
            CertificateLabels.TypeOf(x.CertificateType),
            x.IssuedBy,
            x.IssuedDate,
            x.ExpiryDate,
            x.FileUrl,
            daysUntilExpiry,
            isExpiringSoon,
            isExpired,
            x.CreatedAt);
    }

    private static byte ParseByte(string? raw, byte fallback) =>
        byte.TryParse(raw, out var value) ? value : fallback;
}
