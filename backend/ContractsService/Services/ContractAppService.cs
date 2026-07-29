using ContractsService.Dto;
using ContractsService.Entities;
using ContractsService.Messaging;
using ContractsService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace ContractsService.Services;

public interface IContractAppService
{
    Task<List<ContractDto>> GetAllAsync(byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null);
    Task<PagedResultDto<ContractDto>> GetPagedAsync(
        PagedQuery query, byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null,
        int? expiringDays = null);
    Task<byte[]> ExportAsync(string? q, TabularFormat format, byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null,
        int? expiringDays = null);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<List<ContractDto>> GetExpiringAsync(int withinDays = 30);
    Task<(ContractDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(ContractDto? Result, string? Error)> CreateAsync(CreateContractDto dto);
    Task<(ContractDto? Result, string? Error)> UpdateAsync(Guid id, UpdateContractDto dto);
    Task<(ContractDto? Result, string? Error)> AssignAsync(Guid id, AssignContractDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}

public class ContractAppService : IContractAppService
{
    public static readonly string[] ImportHeaders =
    [
        "ContractCode", "StaffUsername", "TypeName", "StartDate", "EndDate",
        "Salary", "Allowance", "WorkingHours", "Status", "SignedDate", "Notes"
    ];

    private const int ExpiringSoonDays = 30;

    private readonly IContractRepository _contracts;
    private readonly ITypesApiClient _types;
    private readonly IUsersApiClient _users;

    public ContractAppService(IContractRepository contracts, ITypesApiClient types, IUsersApiClient users)
    {
        _contracts = contracts;
        _types = types;
        _users = users;
    }

    public async Task<List<ContractDto>> GetAllAsync(
        byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null)
    {
        await RefreshExpiredAsync();
        var list = await _contracts.GetAllAsync(status, typeItemId, userId, unassignedOnly);
        return await MapListAsync(list);
    }

    public async Task<PagedResultDto<ContractDto>> GetPagedAsync(
        PagedQuery query, byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null,
        int? expiringDays = null)
    {
        await RefreshExpiredAsync();
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _contracts.GetPagedAsync(
            page, pageSize, q, status, typeItemId, userId, unassignedOnly, expiringDays);
        var dtos = await MapListAsync(items.ToList());
        return PagedResultDto<ContractDto>.From(
            PagedResult<ContractDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(
        string? q, TabularFormat format, byte? status = null, Guid? typeItemId = null, Guid? userId = null, bool? unassignedOnly = null,
        int? expiringDays = null)
    {
        await RefreshExpiredAsync();
        var list = await _contracts.SearchAllAsync(q, status, typeItemId, userId, unassignedOnly, expiringDays);
        var users = await _users.GetAllAsync();
        var userById = users.ToDictionary(u => u.Id);
        var typeNames = await _types.GetNameMapAsync();

        var rows = list.Select(c =>
        {
            var username = c.UserId is Guid uid && userById.TryGetValue(uid, out var u) ? u.Username : null;
            return (IReadOnlyList<string?>)
            [
                c.ContractCode,
                username,
                typeNames.GetValueOrDefault(c.TypeItemId),
                c.StartDate.ToString("yyyy-MM-dd"),
                c.EndDate?.ToString("yyyy-MM-dd"),
                c.Salary.ToString(),
                c.Allowance.ToString(),
                c.WorkingHours.ToString(),
                ((byte)c.Status).ToString(),
                c.SignedDate?.ToString("yyyy-MM-dd"),
                c.Notes,
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "Contracts");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Contracts"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Contracts");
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
                if (!TabularIO.TryGetRequired(row, "ContractCode", out var contractCode, out var err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "TypeName", out var typeName, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "StartDate", out var startRaw, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!DateOnly.TryParse(startRaw, out var startDate))
                {
                    errors.Add(new ImportRowError(rowNumber, "StartDate không hợp lệ (yyyy-MM-dd)"));
                    continue;
                }

                var type = await _types.GetByNameAsync(typeName);
                if (type is null)
                {
                    errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy loại hợp đồng '{typeName}'"));
                    continue;
                }

                Guid? userId = null;
                var staffUsername = TabularIO.Get(row, "StaffUsername");
                if (!string.IsNullOrWhiteSpace(staffUsername))
                {
                    var user = await _users.GetByUsernameAsync(staffUsername);
                    if (user is null)
                    {
                        errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy nhân viên '{staffUsername}'"));
                        continue;
                    }
                    userId = user.Id;
                }

                DateOnly? endDate = null;
                var endRaw = TabularIO.Get(row, "EndDate");
                if (!string.IsNullOrWhiteSpace(endRaw))
                {
                    if (!DateOnly.TryParse(endRaw, out var parsedEnd))
                    {
                        errors.Add(new ImportRowError(rowNumber, "EndDate không hợp lệ (yyyy-MM-dd)"));
                        continue;
                    }
                    endDate = parsedEnd;
                }

                var salary = ParseDecimal(TabularIO.Get(row, "Salary"), 0);
                var allowance = ParseDecimal(TabularIO.Get(row, "Allowance"), 0);
                var workingHours = ParseInt(TabularIO.Get(row, "WorkingHours"), 40);
                var status = ParseByte(TabularIO.Get(row, "Status"), (byte)ContractStatus.Draft);

                DateOnly? signedDate = null;
                var signedRaw = TabularIO.Get(row, "SignedDate");
                if (!string.IsNullOrWhiteSpace(signedRaw))
                {
                    if (!DateOnly.TryParse(signedRaw, out var parsedSigned))
                    {
                        errors.Add(new ImportRowError(rowNumber, "SignedDate không hợp lệ (yyyy-MM-dd)"));
                        continue;
                    }
                    signedDate = parsedSigned;
                }

                var notes = TabularIO.Get(row, "Notes");
                var existing = await _contracts.GetByCodeAsync(contractCode.Trim().ToUpperInvariant());

                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateContractDto(
                        contractCode, userId, type.Id, startDate, endDate,
                        salary, allowance, workingHours, status, signedDate, notes));
                    if (error is not null)
                    {
                        errors.Add(new ImportRowError(rowNumber, error));
                        continue;
                    }
                    created++;
                    _ = result;
                }
                else
                {
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateContractDto(
                        contractCode, userId, type.Id, startDate, endDate,
                        salary, allowance, workingHours, status, signedDate, notes));
                    if (error is not null)
                    {
                        errors.Add(new ImportRowError(rowNumber, error));
                        continue;
                    }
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

    public async Task<List<ContractDto>> GetExpiringAsync(int withinDays = 30)
    {
        await RefreshExpiredAsync();
        var days = Math.Clamp(withinDays, 1, 365);
        var list = await _contracts.GetExpiringAsync(days);
        return await MapListAsync(list);
    }

    public async Task<(ContractDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        await RefreshExpiredAsync();
        var contract = await _contracts.GetByIdAsync(id);
        if (contract is null) return (null, "Không tìm thấy hợp đồng");
        return (await MapOneAsync(contract), null);
    }

    public async Task<(ContractDto? Result, string? Error)> CreateAsync(CreateContractDto dto)
    {
        var (code, notes, status, userId, error) = await ValidateAsync(
            dto.ContractCode, dto.UserId, dto.TypeItemId, dto.StartDate, dto.EndDate,
            dto.Salary, dto.Allowance, dto.WorkingHours, dto.Status, dto.Notes, excludeId: null);
        if (error is not null) return (null, error);

        status = ApplyExpiry(status, dto.EndDate);

        var contract = new Contract
        {
            Id = Guid.NewGuid(),
            ContractCode = code!,
            UserId = userId,
            TypeItemId = dto.TypeItemId,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Salary = dto.Salary,
            Allowance = dto.Allowance,
            WorkingHours = dto.WorkingHours,
            Status = status,
            SignedDate = dto.SignedDate,
            Notes = notes!,
            CreatedAt = DateTime.UtcNow,
        };

        await _contracts.AddAsync(contract);
        return (await MapOneAsync(contract), null);
    }

    public async Task<(ContractDto? Result, string? Error)> UpdateAsync(Guid id, UpdateContractDto dto)
    {
        var contract = await _contracts.GetByIdAsync(id);
        if (contract is null) return (null, "Không tìm thấy hợp đồng");

        var (code, notes, status, userId, error) = await ValidateAsync(
            dto.ContractCode, dto.UserId, dto.TypeItemId, dto.StartDate, dto.EndDate,
            dto.Salary, dto.Allowance, dto.WorkingHours, dto.Status, dto.Notes, excludeId: id);
        if (error is not null) return (null, error);

        status = ApplyExpiry(status, dto.EndDate);

        contract.ContractCode = code!;
        contract.UserId = userId;
        contract.TypeItemId = dto.TypeItemId;
        contract.StartDate = dto.StartDate;
        contract.EndDate = dto.EndDate;
        contract.Salary = dto.Salary;
        contract.Allowance = dto.Allowance;
        contract.WorkingHours = dto.WorkingHours;
        contract.Status = status;
        contract.SignedDate = dto.SignedDate;
        contract.Notes = notes!;
        contract.UpdatedAt = DateTime.UtcNow;

        await _contracts.UpdateAsync(contract);
        return (await MapOneAsync(contract), null);
    }

    public async Task<(ContractDto? Result, string? Error)> AssignAsync(Guid id, AssignContractDto dto)
    {
        var contract = await _contracts.GetByIdAsync(id);
        if (contract is null) return (null, "Không tìm thấy hợp đồng");

        if (dto.UserId.HasValue)
        {
            if (await _users.GetByIdAsync(dto.UserId.Value) is null)
                return (null, "Không tìm thấy nhân viên (UserId)");
            contract.UserId = dto.UserId;
        }
        else
        {
            contract.UserId = null;
        }

        contract.UpdatedAt = DateTime.UtcNow;
        await _contracts.UpdateAsync(contract);
        return (await MapOneAsync(contract), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await _contracts.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy hợp đồng");
    }

    private Task RefreshExpiredAsync() =>
        _contracts.MarkExpiredAsync(DateOnly.FromDateTime(DateTime.UtcNow));

    private async Task<(string? Code, string? Notes, ContractStatus Status, Guid? UserId, string? Error)> ValidateAsync(
        string contractCode,
        Guid? userId,
        Guid typeItemId,
        DateOnly startDate,
        DateOnly? endDate,
        decimal salary,
        decimal allowance,
        int workingHours,
        byte status,
        string? notes,
        Guid? excludeId)
    {
        var code = NormalizeCode(contractCode);
        if (code is null) return (null, null, default, null, "Mã hợp đồng không hợp lệ (tối đa 50 ký tự)");
        if (await _contracts.CodeExistsAsync(code, excludeId))
            return (null, null, default, null, "Mã hợp đồng đã tồn tại");

        if (typeItemId == Guid.Empty)
            return (null, null, default, null, "Loại hợp đồng không hợp lệ");
        if (await _types.GetByIdAsync(typeItemId) is null)
            return (null, null, default, null, "Không tìm thấy loại hợp đồng (TypeItemId)");

        if (userId.HasValue && await _users.GetByIdAsync(userId.Value) is null)
            return (null, null, default, null, "Không tìm thấy nhân viên (UserId)");

        if (endDate is not null && endDate < startDate)
            return (null, null, default, null, "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu");

        if (!ContractStatusLabels.IsValid(status))
            return (null, null, default, null, "Trạng thái không hợp lệ");

        if (salary < 0 || allowance < 0)
            return (null, null, default, null, "Lương / phụ cấp không được âm");
        if (workingHours < 0 || workingHours > 24 * 7)
            return (null, null, default, null, "Số giờ làm không hợp lệ");

        var trimmedNotes = (notes ?? "").Trim();
        if (trimmedNotes.Length > 255)
            return (null, null, default, null, "Ghi chú tối đa 255 ký tự");

        return (code, trimmedNotes, (ContractStatus)status, userId, null);
    }

    private async Task<List<ContractDto>> MapListAsync(List<Contract> list)
    {
        var typeNames = await _types.GetNameMapAsync();
        var userNames = await _users.GetNameMapAsync();
        return list.Select(c => ToDto(
            c,
            typeNames.GetValueOrDefault(c.TypeItemId),
            c.UserId is Guid uid ? userNames.GetValueOrDefault(uid) : null)).ToList();
    }

    private async Task<ContractDto> MapOneAsync(Contract c)
    {
        var type = await _types.GetByIdAsync(c.TypeItemId);
        string? userName = null;
        if (c.UserId is Guid uid)
            userName = (await _users.GetByIdAsync(uid))?.FullName;
        return ToDto(c, type?.Name, userName);
    }

    private static ContractStatus ApplyExpiry(ContractStatus status, DateOnly? endDate)
    {
        if (status != ContractStatus.Active || endDate is null) return status;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return endDate < today ? ContractStatus.Expired : status;
    }

    private static string? NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var normalized = code.Trim().ToUpperInvariant();
        return normalized.Length <= 50 ? normalized : null;
    }

    private static ContractDto ToDto(Contract c, string? typeName, string? userName)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        int? daysUntilEnd = c.EndDate is null ? null : c.EndDate.Value.DayNumber - today.DayNumber;
        var isExpiringSoon = c.Status == ContractStatus.Active
            && daysUntilEnd is >= 0 and <= ExpiringSoonDays;

        return new ContractDto(
            c.Id,
            c.ContractCode,
            c.UserId,
            userName,
            c.TypeItemId,
            typeName,
            c.StartDate,
            c.EndDate,
            c.Salary,
            c.Allowance,
            c.WorkingHours,
            (byte)c.Status,
            ContractStatusLabels.Of(c.Status),
            c.SignedDate,
            c.Notes,
            daysUntilEnd,
            isExpiringSoon,
            c.CreatedAt,
            c.UpdatedAt);
    }

    private static decimal ParseDecimal(string? raw, decimal fallback) =>
        decimal.TryParse(raw, out var value) ? value : fallback;

    private static int ParseInt(string? raw, int fallback) =>
        int.TryParse(raw, out var value) ? value : fallback;

    private static byte ParseByte(string? raw, byte fallback) =>
        byte.TryParse(raw, out var value) ? value : fallback;
}
