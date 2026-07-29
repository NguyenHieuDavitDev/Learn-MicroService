using InsuranceService.Dto;
using InsuranceService.Entities;
using InsuranceService.Messaging;
using InsuranceService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace InsuranceService.Services;

public interface IInsuranceAppService
{
    Task<List<InsuranceInfoDto>> GetAllAsync(Guid? staffId = null, byte? insuranceType = null, byte? status = null);
    Task<PagedResultDto<InsuranceInfoDto>> GetPagedAsync(
        PagedQuery query, Guid? staffId = null, byte? insuranceType = null, byte? status = null,
        int? expiringDays = null);
    Task<byte[]> ExportAsync(string? q, TabularFormat format, Guid? staffId = null, byte? insuranceType = null, byte? status = null,
        int? expiringDays = null);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<List<InsuranceInfoDto>> GetExpiringAsync(int withinDays = 30);
    Task<(InsuranceInfoDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(InsuranceInfoDto? Result, string? Error)> CreateAsync(CreateInsuranceInfoDto dto);
    Task<(InsuranceInfoDto? Result, string? Error)> UpdateAsync(Guid id, UpdateInsuranceInfoDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}

public class InsuranceAppService : IInsuranceAppService
{
    public static readonly string[] ImportHeaders =
    [
        "StaffUsername", "InsuranceNumber", "InsuranceType", "Provider",
        "StartDate", "EndDate", "SalaryBase", "Status"
    ];

    private const int ExpiringSoonDays = 30;

    private readonly IInsuranceRepository _insurances;
    private readonly IUsersApiClient _users;

    public InsuranceAppService(IInsuranceRepository insurances, IUsersApiClient users)
    {
        _insurances = insurances;
        _users = users;
    }

    public async Task<List<InsuranceInfoDto>> GetAllAsync(
        Guid? staffId = null, byte? insuranceType = null, byte? status = null)
    {
        await RefreshExpiredAsync();
        var list = await _insurances.GetAllAsync(staffId, insuranceType, status);
        return await MapListAsync(list);
    }

    public async Task<PagedResultDto<InsuranceInfoDto>> GetPagedAsync(
        PagedQuery query, Guid? staffId = null, byte? insuranceType = null, byte? status = null,
        int? expiringDays = null)
    {
        await RefreshExpiredAsync();
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _insurances.GetPagedAsync(
            page, pageSize, q, staffId, insuranceType, status, expiringDays);
        var dtos = await MapListAsync(items.ToList());
        return PagedResultDto<InsuranceInfoDto>.From(
            PagedResult<InsuranceInfoDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(
        string? q, TabularFormat format, Guid? staffId = null, byte? insuranceType = null, byte? status = null,
        int? expiringDays = null)
    {
        await RefreshExpiredAsync();
        var list = await _insurances.SearchAllAsync(q, staffId, insuranceType, status, expiringDays);
        var users = await _users.GetAllAsync();
        var userById = users.ToDictionary(u => u.Id);
        var rows = list.Select(x =>
        {
            var username = userById.TryGetValue(x.StaffId, out var u) ? u.Username : null;
            return (IReadOnlyList<string?>)
            [
                username,
                x.InsuranceNumber,
                ((byte)x.InsuranceType).ToString(),
                x.Provider,
                x.StartDate.ToString("yyyy-MM-dd"),
                x.EndDate?.ToString("yyyy-MM-dd"),
                x.SalaryBase.ToString(),
                ((byte)x.Status).ToString(),
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "Insurance");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Insurance"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Insurance");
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
                if (!TabularIO.TryGetRequired(row, "InsuranceNumber", out var number, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }

                var user = await _users.GetByUsernameAsync(staffUsername);
                if (user is null)
                {
                    errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy nhân viên '{staffUsername}'"));
                    continue;
                }

                if (!TabularIO.TryGetRequired(row, "StartDate", out var startRaw, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!DateOnly.TryParse(startRaw, out var startDate))
                {
                    errors.Add(new ImportRowError(rowNumber, "StartDate không hợp lệ"));
                    continue;
                }

                var type = ParseByte(TabularIO.Get(row, "InsuranceType"), (byte)InsuranceType.Bhxh);
                var status = ParseByte(TabularIO.Get(row, "Status"), (byte)InsuranceStatus.Draft);
                var salaryBase = ParseDecimal(TabularIO.Get(row, "SalaryBase"), 0);
                var provider = TabularIO.Get(row, "Provider");

                DateOnly? endDate = null;
                var endRaw = TabularIO.Get(row, "EndDate");
                if (!string.IsNullOrWhiteSpace(endRaw))
                {
                    if (!DateOnly.TryParse(endRaw, out var parsedEnd))
                    {
                        errors.Add(new ImportRowError(rowNumber, "EndDate không hợp lệ"));
                        continue;
                    }
                    endDate = parsedEnd;
                }

                var normalized = number.Trim().ToUpperInvariant();
                var existing = await _insurances.GetByNumberAsync(normalized);
                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateInsuranceInfoDto(
                        user.Id, normalized, type, provider, startDate, endDate, salaryBase, status));
                    if (error is not null) { errors.Add(new ImportRowError(rowNumber, error)); continue; }
                    created++;
                    _ = result;
                }
                else
                {
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateInsuranceInfoDto(
                        user.Id, normalized, type, provider, startDate, endDate, salaryBase, status));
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

    public async Task<List<InsuranceInfoDto>> GetExpiringAsync(int withinDays = 30)
    {
        await RefreshExpiredAsync();
        var days = Math.Clamp(withinDays, 1, 365);
        var list = await _insurances.GetExpiringAsync(days);
        return await MapListAsync(list);
    }

    public async Task<(InsuranceInfoDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        await RefreshExpiredAsync();
        var entity = await _insurances.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy bảo hiểm");
        return (await MapOneAsync(entity), null);
    }

    public async Task<(InsuranceInfoDto? Result, string? Error)> CreateAsync(CreateInsuranceInfoDto dto)
    {
        var (number, provider, type, status, error) = await ValidateAsync(
            dto.StaffId, dto.InsuranceNumber, dto.InsuranceType, dto.Provider,
            dto.StartDate, dto.EndDate, dto.SalaryBase, dto.Status, excludeId: null);
        if (error is not null) return (null, error);

        status = ApplyExpiry(status, dto.EndDate);

        var entity = new InsuranceInfo
        {
            Id = Guid.NewGuid(),
            StaffId = dto.StaffId,
            InsuranceNumber = number!,
            InsuranceType = type,
            Provider = provider!,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            SalaryBase = dto.SalaryBase,
            Status = status,
            CreatedAt = DateTime.UtcNow,
        };

        await _insurances.AddAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(InsuranceInfoDto? Result, string? Error)> UpdateAsync(Guid id, UpdateInsuranceInfoDto dto)
    {
        var entity = await _insurances.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy bảo hiểm");

        var (number, provider, type, status, error) = await ValidateAsync(
            dto.StaffId, dto.InsuranceNumber, dto.InsuranceType, dto.Provider,
            dto.StartDate, dto.EndDate, dto.SalaryBase, dto.Status, excludeId: id);
        if (error is not null) return (null, error);

        status = ApplyExpiry(status, dto.EndDate);

        entity.StaffId = dto.StaffId;
        entity.InsuranceNumber = number!;
        entity.InsuranceType = type;
        entity.Provider = provider!;
        entity.StartDate = dto.StartDate;
        entity.EndDate = dto.EndDate;
        entity.SalaryBase = dto.SalaryBase;
        entity.Status = status;
        entity.UpdatedAt = DateTime.UtcNow;

        await _insurances.UpdateAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await _insurances.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy bảo hiểm");
    }

    private Task RefreshExpiredAsync() =>
        _insurances.MarkExpiredAsync(DateOnly.FromDateTime(DateTime.UtcNow));

    private async Task<(string? Number, string? Provider, InsuranceType Type, InsuranceStatus Status, string? Error)> ValidateAsync(
        Guid staffId,
        string insuranceNumber,
        byte insuranceType,
        string? provider,
        DateOnly startDate,
        DateOnly? endDate,
        decimal salaryBase,
        byte status,
        Guid? excludeId)
    {
        if (staffId == Guid.Empty)
            return (null, null, default, default, "Nhân viên không hợp lệ");
        if (await _users.GetByIdAsync(staffId) is null)
            return (null, null, default, default, "Không tìm thấy nhân viên (StaffId)");

        var number = NormalizeNumber(insuranceNumber);
        if (number is null)
            return (null, null, default, default, "Số bảo hiểm không hợp lệ (tối đa 50 ký tự)");
        if (await _insurances.NumberExistsAsync(number, excludeId))
            return (null, null, default, default, "Số bảo hiểm đã tồn tại");

        if (!InsuranceLabels.IsValidType(insuranceType))
            return (null, null, default, default, "Loại bảo hiểm không hợp lệ (1=BHXH, 2=BHYT, 3=Nghề nghiệp)");
        if (!InsuranceLabels.IsValidStatus(status))
            return (null, null, default, default, "Trạng thái không hợp lệ");

        if (endDate is not null && endDate < startDate)
            return (null, null, default, default, "Ngày hết hạn phải sau hoặc bằng ngày bắt đầu");

        if (salaryBase < 0)
            return (null, null, default, default, "Lương đóng BH không được âm");

        var providerName = (provider ?? "").Trim();
        if (providerName.Length > 150)
            return (null, null, default, default, "Đơn vị bảo hiểm tối đa 150 ký tự");

        return (number, providerName, (InsuranceType)insuranceType, (InsuranceStatus)status, null);
    }

    private async Task<List<InsuranceInfoDto>> MapListAsync(List<InsuranceInfo> list)
    {
        var names = await _users.GetNameMapAsync();
        return list.Select(x => ToDto(x, names.GetValueOrDefault(x.StaffId))).ToList();
    }

    private async Task<InsuranceInfoDto> MapOneAsync(InsuranceInfo x)
    {
        var user = await _users.GetByIdAsync(x.StaffId);
        return ToDto(x, user?.FullName);
    }

    private static InsuranceStatus ApplyExpiry(InsuranceStatus status, DateOnly? endDate)
    {
        if (status != InsuranceStatus.Active || endDate is null) return status;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return endDate < today ? InsuranceStatus.Expired : status;
    }

    private static string? NormalizeNumber(string? number)
    {
        if (string.IsNullOrWhiteSpace(number)) return null;
        var normalized = number.Trim().ToUpperInvariant();
        return normalized.Length <= 50 ? normalized : null;
    }

    private static InsuranceInfoDto ToDto(InsuranceInfo x, string? staffName)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        int? daysUntilEnd = x.EndDate is null ? null : x.EndDate.Value.DayNumber - today.DayNumber;
        var isExpiringSoon = x.Status == InsuranceStatus.Active
            && daysUntilEnd is >= 0 and <= ExpiringSoonDays;

        return new InsuranceInfoDto(
            x.Id,
            x.StaffId,
            staffName,
            x.InsuranceNumber,
            (byte)x.InsuranceType,
            InsuranceLabels.TypeOf(x.InsuranceType),
            x.Provider,
            x.StartDate,
            x.EndDate,
            x.SalaryBase,
            (byte)x.Status,
            InsuranceLabels.StatusOf(x.Status),
            daysUntilEnd,
            isExpiringSoon,
            x.CreatedAt,
            x.UpdatedAt);
    }

    private static decimal ParseDecimal(string? raw, decimal fallback) =>
        decimal.TryParse(raw, out var value) ? value : fallback;

    private static byte ParseByte(string? raw, byte fallback) =>
        byte.TryParse(raw, out var value) ? value : fallback;
}
