using RolesService.Dto;
using RolesService.Entities;
using RolesService.Messaging;
using RolesService.Repositories;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace RolesService.Services;

public interface IRoleAppService
{
    Task<List<RoleDto>> GetAllAsync();
    Task<PagedResultDto<RoleDto>> GetPagedAsync(PagedQuery query);
    Task<(RoleDto? Result, string? Error)> GetByIdAsync(int id);
    Task<(RoleDto? Result, string? Error)> GetByNameAsync(string name);
    Task<(RoleDto? Result, string? Error)> CreateAsync(CreateRoleDto dto);
    Task<(RoleDto? Result, string? Error)> UpdateAsync(int id, UpdateRoleDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
    Task<byte[]> ExportAsync(string? q, TabularFormat format);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
}

public class RoleAppService : IRoleAppService
{
    public static readonly string[] ImportHeaders = ["Name", "Description", "IsActive", "PermissionCodes"];

    private readonly IRoleRepository _roles;
    private readonly IPermissionsApiClient _permissions;

    public RoleAppService(IRoleRepository roles, IPermissionsApiClient permissions)
    {
        _roles = roles;
        _permissions = permissions;
    }

    public async Task<List<RoleDto>> GetAllAsync()
    {
        var roles = await _roles.GetAllAsync();
        var map = await _roles.GetPermissionIdsByRoleIdsAsync(roles.Select(r => r.Id));
        var catalog = await SafeGetCatalogAsync();
        return roles.Select(r => ToDto(r, map.GetValueOrDefault(r.Id) ?? [], catalog)).ToList();
    }

    public async Task<PagedResultDto<RoleDto>> GetPagedAsync(PagedQuery query)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _roles.GetPagedAsync(page, pageSize, q);
        var map = await _roles.GetPermissionIdsByRoleIdsAsync(items.Select(r => r.Id));
        var catalog = await SafeGetCatalogAsync();
        var dtos = items.Select(r => ToDto(r, map.GetValueOrDefault(r.Id) ?? [], catalog)).ToList();
        return PagedResultDto<RoleDto>.From(PagedResult<RoleDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<(RoleDto? Result, string? Error)> GetByIdAsync(int id)
    {
        var role = await _roles.GetByIdAsync(id);
        if (role is null) return (null, "Không tìm thấy vai trò");
        return (await MapAsync(role), null);
    }

    public async Task<(RoleDto? Result, string? Error)> GetByNameAsync(string name)
    {
        var role = await _roles.GetByNameAsync(name);
        if (role is null) return (null, "Không tìm thấy vai trò");
        return (await MapAsync(role), null);
    }

    public async Task<(RoleDto? Result, string? Error)> CreateAsync(CreateRoleDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return (null, "Tên vai trò không được để trống");

        var name = dto.Name.Trim();
        if (await _roles.NameExistsAsync(name))
            return (null, "Tên vai trò đã tồn tại");

        var permissionIds = dto.PermissionIds?.Distinct().ToList() ?? [];
        var (ok, permError, _) = await _permissions.ValidateIdsAsync(permissionIds);
        if (!ok) return (null, permError);

        var role = new AppRole
        {
            Name = name,
            Description = dto.Description?.Trim() ?? "",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };

        await _roles.AddAsync(role);
        if (permissionIds.Count > 0)
            await _roles.SetPermissionsAsync(role.Id, permissionIds);

        return (await MapAsync(role), null);
    }

    public async Task<(RoleDto? Result, string? Error)> UpdateAsync(int id, UpdateRoleDto dto)
    {
        var role = await _roles.GetByIdAsync(id);
        if (role is null) return (null, "Không tìm thấy vai trò");

        if (dto.Name is not null)
        {
            var name = dto.Name.Trim();
            if (await _roles.NameExistsAsync(name, id))
                return (null, "Tên vai trò đã tồn tại");
            role.Name = name;
        }

        if (dto.Description is not null)
            role.Description = dto.Description.Trim();

        if (dto.IsActive.HasValue)
            role.IsActive = dto.IsActive.Value;

        if (IsBuiltInRole(role.Name) && !role.IsActive)
            return (null, "Không thể vô hiệu hóa vai trò hệ thống");

        if (dto.PermissionIds is not null)
        {
            var permissionIds = dto.PermissionIds.Distinct().ToList();
            var (ok, permError, _) = await _permissions.ValidateIdsAsync(permissionIds);
            if (!ok) return (null, permError);
            await _roles.SetPermissionsAsync(id, permissionIds);
        }

        await _roles.UpdateAsync(role);
        return (await MapAsync(role), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var role = await _roles.GetByIdAsync(id);
        if (role is null) return (false, "Không tìm thấy vai trò");

        if (IsBuiltInRole(role.Name))
            return (false, "Không thể xóa vai trò hệ thống (Admin, Teacher, Student)");

        var deleted = await _roles.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy vai trò");
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format)
    {
        var roles = await _roles.SearchAllAsync(q);
        var permMap = await _roles.GetPermissionIdsByRoleIdsAsync(roles.Select(r => r.Id));
        var catalog = await SafeGetCatalogAsync();
        var rows = roles.Select(r =>
        {
            var codes = (permMap.GetValueOrDefault(r.Id) ?? [])
                .Select(id => catalog.TryGetValue(id, out var p) ? p.Code : null)
                .Where(c => c is not null)
                .OrderBy(c => c)
                .ToList();
            return (IReadOnlyList<string?>)
            [
                r.Name,
                r.Description,
                r.IsActive ? "true" : "false",
                string.Join(';', codes),
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "Roles");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Roles"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Roles");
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
                if (!TabularIO.TryGetRequired(row, "Name", out var name, out var err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }

                var description = TabularIO.Get(row, "Description") ?? "";
                var isActiveRaw = TabularIO.Get(row, "IsActive");
                var isActive = string.IsNullOrWhiteSpace(isActiveRaw) || ParseBool(isActiveRaw, defaultValue: true);

                var permissionCodes = ParseSemicolonList(TabularIO.Get(row, "PermissionCodes"));
                var (permOk, permError, permissionIds) = await ResolvePermissionIdsFromCodesAsync(permissionCodes);
                if (!permOk)
                {
                    errors.Add(new ImportRowError(rowNumber, permError!));
                    continue;
                }

                var existing = await _roles.GetByNameAsync(name.Trim());
                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateRoleDto(name, description, permissionIds));
                    if (error is not null)
                    {
                        errors.Add(new ImportRowError(rowNumber, error));
                        continue;
                    }
                    if (!isActive)
                    {
                        var (updatedRole, deactivateError) = await UpdateAsync(result!.Id, new UpdateRoleDto(null, null, false, permissionIds));
                        if (deactivateError is not null)
                        {
                            errors.Add(new ImportRowError(rowNumber, deactivateError));
                            continue;
                        }
                        _ = updatedRole;
                    }
                    created++;
                }
                else
                {
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateRoleDto(name, description, isActive, permissionIds));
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
        foreach (var code in codes)
        {
            var normalized = code.Trim().ToUpperInvariant();
            if (!byCode.TryGetValue(normalized, out var perm))
                missing.Add(code);
            else
                ids.Add(perm.Id);
        }

        if (missing.Count > 0)
            return (false, $"Permission không tồn tại: {string.Join(", ", missing)}", []);

        return (true, null, ids.Distinct().ToList());
    }

    private async Task<RoleDto> MapAsync(AppRole role)
    {
        var ids = await _roles.GetPermissionIdsAsync(role.Id);
        var catalog = await SafeGetCatalogAsync();
        return ToDto(role, ids, catalog);
    }

    private async Task<Dictionary<Guid, ExternalPermissionDto>> SafeGetCatalogAsync()
    {
        try
        {
            var list = await _permissions.GetAllAsync();
            return list.ToDictionary(p => p.Id);
        }
        catch
        {
            return new Dictionary<Guid, ExternalPermissionDto>();
        }
    }

    private static bool IsBuiltInRole(string name) =>
        name is AppRoles.Admin or AppRoles.Teacher or AppRoles.Student;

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

    private static RoleDto ToDto(
        AppRole role,
        IReadOnlyList<Guid> permissionIds,
        IReadOnlyDictionary<Guid, ExternalPermissionDto> catalog)
    {
        var items = permissionIds
            .Select(id => catalog.TryGetValue(id, out var p)
                ? new RolePermissionItemDto(p.Id, p.Code, p.Description)
                : new RolePermissionItemDto(id, id.ToString("N")[..8].ToUpperInvariant(), "(permission đã gỡ)"))
            .OrderBy(p => p.Code)
            .ToList();

        return new RoleDto(
            role.Id,
            role.Name,
            role.Description,
            role.IsActive,
            role.CreatedAt,
            permissionIds.ToList(),
            items);
    }
}
