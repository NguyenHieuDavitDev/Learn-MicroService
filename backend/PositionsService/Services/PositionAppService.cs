using PositionsService.Dto;
using PositionsService.Entities;
using PositionsService.Messaging;
using PositionsService.Repositories;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace PositionsService.Services;

public interface IPositionAppService
{
    Task<List<PositionDto>> GetAllAsync();
    Task<PagedResultDto<PositionDto>> GetPagedAsync(PagedQuery query);
    Task<(PositionDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(PositionDto? Result, string? Error)> GetByCodeAsync(string code);
    Task<List<PositionDto>> ResolveAsync(IReadOnlyList<Guid> ids);
    Task<List<PositionDto>> ResolveByCodesAsync(IReadOnlyList<string> codes);
    Task<(PositionDto? Result, string? Error)> CreateAsync(CreatePositionDto dto);
    Task<(PositionDto? Result, string? Error)> UpdateAsync(Guid id, UpdatePositionDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
    Task<byte[]> ExportAsync(string? q, TabularFormat format);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
}

public class PositionAppService : IPositionAppService
{
    public static readonly string[] ImportHeaders =
    [
        "Code", "Name", "Description", "Level", "IsManagement", "DefaultRoleName", "PermissionCodes"
    ];

    private readonly IPositionRepository _positions;
    private readonly IPermissionsApiClient _permissions;

    public PositionAppService(IPositionRepository positions, IPermissionsApiClient permissions)
    {
        _positions = positions;
        _permissions = permissions;
    }

    public async Task<List<PositionDto>> GetAllAsync()
    {
        var list = await _positions.GetAllAsync();
        return await MapListAsync(list);
    }

    public async Task<PagedResultDto<PositionDto>> GetPagedAsync(PagedQuery query)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _positions.GetPagedAsync(page, pageSize, q);
        var dtos = await MapListAsync(items.ToList());
        return PagedResultDto<PositionDto>.From(PagedResult<PositionDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<(PositionDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var position = await _positions.GetByIdAsync(id);
        return position is null ? (null, "Không tìm thấy chức vụ") : (await MapOneAsync(position), null);
    }

    public async Task<(PositionDto? Result, string? Error)> GetByCodeAsync(string code)
    {
        var normalized = NormalizeCode(code);
        if (normalized is null) return (null, "Mã chức vụ không hợp lệ");

        var position = await _positions.GetByCodeAsync(normalized);
        return position is null ? (null, "Không tìm thấy chức vụ") : (await MapOneAsync(position), null);
    }

    public async Task<List<PositionDto>> ResolveAsync(IReadOnlyList<Guid> ids)
    {
        var list = await _positions.GetByIdsAsync(ids);
        return await MapListAsync(list);
    }

    public async Task<List<PositionDto>> ResolveByCodesAsync(IReadOnlyList<string> codes)
    {
        var list = await _positions.GetByCodesAsync(codes);
        return await MapListAsync(list);
    }

    public async Task<(PositionDto? Result, string? Error)> CreateAsync(CreatePositionDto dto)
    {
        var code = NormalizeCode(dto.Code);
        if (code is null) return (null, "Mã chức vụ không hợp lệ");
        if (string.IsNullOrWhiteSpace(dto.Name)) return (null, "Tên chức vụ không được để trống");
        if (await _positions.CodeExistsAsync(code)) return (null, "Mã chức vụ đã tồn tại");

        var roleError = ValidateDefaultRole(dto.DefaultRoleName);
        if (roleError is not null) return (null, roleError);

        var permissionIds = dto.PermissionIds?.Distinct().ToList() ?? [];
        if (permissionIds.Count > 0)
        {
            var (ok, error, _) = await _permissions.ValidateIdsAsync(permissionIds);
            if (!ok) return (null, error);
        }

        var position = new Position
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim() ?? "",
            Level = dto.Level,
            IsManagement = dto.IsManagement,
            DefaultRoleName = NormalizeRole(dto.DefaultRoleName),
            CreatedAt = DateTime.UtcNow,
        };

        await _positions.AddAsync(position);
        if (permissionIds.Count > 0)
            await _positions.SetPermissionsAsync(position.Id, permissionIds);

        return (await MapOneAsync(position), null);
    }

    public async Task<(PositionDto? Result, string? Error)> UpdateAsync(Guid id, UpdatePositionDto dto)
    {
        var position = await _positions.GetByIdAsync(id);
        if (position is null) return (null, "Không tìm thấy chức vụ");

        if (dto.Code is not null)
        {
            var code = NormalizeCode(dto.Code);
            if (code is null) return (null, "Mã chức vụ không hợp lệ");
            if (await _positions.CodeExistsAsync(code, id)) return (null, "Mã chức vụ đã tồn tại");
            position.Code = code;
        }

        if (dto.Name is not null)
        {
            if (string.IsNullOrWhiteSpace(dto.Name)) return (null, "Tên chức vụ không được để trống");
            position.Name = dto.Name.Trim();
        }

        if (dto.Description is not null)
            position.Description = dto.Description.Trim();

        if (dto.Level.HasValue)
            position.Level = dto.Level.Value;

        if (dto.IsManagement.HasValue)
            position.IsManagement = dto.IsManagement.Value;

        if (dto.DefaultRoleName is not null)
        {
            var roleError = ValidateDefaultRole(dto.DefaultRoleName);
            if (roleError is not null) return (null, roleError);
            position.DefaultRoleName = NormalizeRole(dto.DefaultRoleName);
        }

        if (dto.PermissionIds is not null)
        {
            var permissionIds = dto.PermissionIds.Distinct().ToList();
            if (permissionIds.Count > 0)
            {
                var (ok, error, _) = await _permissions.ValidateIdsAsync(permissionIds);
                if (!ok) return (null, error);
            }
            await _positions.SetPermissionsAsync(id, permissionIds);
        }

        position.UpdatedAt = DateTime.UtcNow;
        await _positions.UpdateAsync(position);
        return (await MapOneAsync(position), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await _positions.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy chức vụ");
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format)
    {
        var positions = await _positions.SearchAllAsync(q);
        var permMap = await _positions.GetPermissionIdsByPositionIdsAsync(positions.Select(p => p.Id));
        var allPerms = await _permissions.GetAllAsync();
        var byId = allPerms.ToDictionary(p => p.Id);
        var rows = positions.Select(p =>
        {
            var codes = (permMap.GetValueOrDefault(p.Id) ?? [])
                .Where(byId.ContainsKey)
                .Select(id => byId[id].Code)
                .OrderBy(c => c)
                .ToList();
            return (IReadOnlyList<string?>)
            [
                p.Code,
                p.Name,
                p.Description,
                p.Level.ToString(),
                p.IsManagement ? "true" : "false",
                p.DefaultRoleName,
                string.Join(';', codes),
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "Positions");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Positions"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Positions");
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
                if (!TabularIO.TryGetRequired(row, "Code", out var code, out var err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "Name", out var name, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }

                var normalized = NormalizeCode(code);
                if (normalized is null)
                {
                    errors.Add(new ImportRowError(rowNumber, "Mã chức vụ không hợp lệ"));
                    continue;
                }

                var description = TabularIO.Get(row, "Description");
                var levelRaw = TabularIO.Get(row, "Level");
                if (string.IsNullOrWhiteSpace(levelRaw) || !int.TryParse(levelRaw, out var level))
                {
                    errors.Add(new ImportRowError(rowNumber, "Level không hợp lệ"));
                    continue;
                }

                var isManagementRaw = TabularIO.Get(row, "IsManagement");
                var isManagement = !string.IsNullOrWhiteSpace(isManagementRaw) && ParseBool(isManagementRaw, defaultValue: false);
                var defaultRoleName = TabularIO.Get(row, "DefaultRoleName");

                var permissionCodes = ParseSemicolonList(TabularIO.Get(row, "PermissionCodes"));
                var (permOk, permError, permissionIds) = await ResolvePermissionIdsFromCodesAsync(permissionCodes);
                if (!permOk)
                {
                    errors.Add(new ImportRowError(rowNumber, permError!));
                    continue;
                }

                var existing = await _positions.GetByCodeAsync(normalized);
                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreatePositionDto(
                        normalized, name, description, level, isManagement, defaultRoleName, permissionIds));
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
                    var (result, error) = await UpdateAsync(existing.Id, new UpdatePositionDto(
                        normalized, name, description, level, isManagement, defaultRoleName, permissionIds));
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

    private async Task<(bool Ok, string? Error, List<Guid> Ids)> ResolvePermissionIdsFromCodesAsync(IReadOnlyList<string> codes)
    {
        if (codes.Count == 0) return (true, null, []);

        var all = await _permissions.GetAllAsync();
        if (all.Count == 0)
            return (false, "Không kết nối được PermissionsService để xác thực quyền", []);

        var byCode = all.ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);
        var ids = new List<Guid>();
        var missing = new List<string>();
        foreach (var rawCode in codes)
        {
            var normalized = rawCode.Trim().ToUpperInvariant();
            if (!byCode.TryGetValue(normalized, out var perm))
                missing.Add(rawCode);
            else
                ids.Add(perm.Id);
        }

        if (missing.Count > 0)
            return (false, $"Permission không tồn tại: {string.Join(", ", missing)}", []);

        return (true, null, ids.Distinct().ToList());
    }

    private async Task<List<PositionDto>> MapListAsync(List<Position> list)
    {
        var permMap = await _positions.GetPermissionIdsByPositionIdsAsync(list.Select(p => p.Id));
        var allPerms = await _permissions.GetAllAsync();
        var byId = allPerms.ToDictionary(p => p.Id);
        return list.Select(p => ToDto(p, permMap.GetValueOrDefault(p.Id) ?? [], byId)).ToList();
    }

    private async Task<PositionDto> MapOneAsync(Position p)
    {
        var permMap = await _positions.GetPermissionIdsByPositionIdsAsync([p.Id]);
        var allPerms = await _permissions.GetAllAsync();
        var byId = allPerms.ToDictionary(x => x.Id);
        return ToDto(p, permMap.GetValueOrDefault(p.Id) ?? [], byId);
    }

    private static PositionDto ToDto(
        Position p,
        List<Guid> permissionIds,
        Dictionary<Guid, ExternalPermissionDto> byId)
    {
        var items = permissionIds
            .Where(byId.ContainsKey)
            .Select(id =>
            {
                var x = byId[id];
                return new PositionPermissionItemDto(x.Id, x.Code, x.Description);
            })
            .ToList();

        return new PositionDto(
            p.Id, p.Code, p.Name, p.Description, p.Level, p.IsManagement, p.DefaultRoleName,
            p.CreatedAt, p.UpdatedAt, permissionIds, items);
    }

    private static string? NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var normalized = code.Trim().ToUpperInvariant().Replace(' ', '_');
        return normalized.Length <= 50 ? normalized : null;
    }

    private static string? NormalizeRole(string? role) =>
        string.IsNullOrWhiteSpace(role) ? null : role.Trim();

    private static string? ValidateDefaultRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return null;
        var name = role.Trim();
        if (name is not (AppRoles.Admin or AppRoles.Teacher or AppRoles.Student))
            return "DefaultRoleName phải là Admin, Teacher hoặc Student";
        return null;
    }

    private static List<string> ParseSemicolonList(string? raw) =>
        string.IsNullOrWhiteSpace(raw)
            ? []
            : raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .ToList();

    private static bool ParseBool(string raw, bool defaultValue)
    {
        if (string.IsNullOrWhiteSpace(raw)) return defaultValue;
        return raw.Trim().ToLowerInvariant() switch
        {
            "1" or "true" or "yes" or "y" => true,
            "0" or "false" or "no" or "n" => false,
            _ => defaultValue,
        };
    }
}
