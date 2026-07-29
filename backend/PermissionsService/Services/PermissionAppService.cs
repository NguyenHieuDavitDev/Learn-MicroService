using PermissionsService.Dto;
using PermissionsService.Entities;
using PermissionsService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace PermissionsService.Services;

public interface IPermissionAppService
{
    Task<List<PermissionDto>> GetAllAsync();
    Task<PagedResultDto<PermissionDto>> GetPagedAsync(PagedQuery query);
    Task<(PermissionDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(PermissionDto? Result, string? Error)> GetByCodeAsync(string code);
    Task<(PermissionDto? Result, string? Error)> CreateAsync(CreatePermissionDto dto);
    Task<(PermissionDto? Result, string? Error)> UpdateAsync(Guid id, UpdatePermissionDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
    Task<byte[]> ExportAsync(string? q, TabularFormat format);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
}

public class PermissionAppService : IPermissionAppService
{
    public static readonly string[] ImportHeaders = ["Code", "Description"];

    private readonly IPermissionRepository _permissions;

    public PermissionAppService(IPermissionRepository permissions) => _permissions = permissions;

    public async Task<List<PermissionDto>> GetAllAsync()
    {
        var permissions = await _permissions.GetAllAsync();
        return permissions.Select(ToDto).ToList();
    }

    public async Task<PagedResultDto<PermissionDto>> GetPagedAsync(PagedQuery query)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _permissions.GetPagedAsync(page, pageSize, q);
        return PagedResultDto<PermissionDto>.From(
            PagedResult<PermissionDto>.Create(items.Select(ToDto).ToList(), page, pageSize, total));
    }

    public async Task<(PermissionDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var permission = await _permissions.GetByIdAsync(id);
        return permission is null ? (null, "Không tìm thấy permission") : (ToDto(permission), null);
    }

    public async Task<(PermissionDto? Result, string? Error)> GetByCodeAsync(string code)
    {
        var normalized = NormalizeCode(code);
        if (normalized is null) return (null, "Mã permission không hợp lệ");

        var permission = await _permissions.GetByCodeAsync(normalized);
        return permission is null ? (null, "Không tìm thấy permission") : (ToDto(permission), null);
    }

    public async Task<(PermissionDto? Result, string? Error)> CreateAsync(CreatePermissionDto dto)
    {
        var code = NormalizeCode(dto.Code);
        if (code is null) return (null, "Mã permission không hợp lệ");
        if (string.IsNullOrWhiteSpace(dto.Description)) return (null, "Mô tả không được để trống");
        if (await _permissions.CodeExistsAsync(code)) return (null, "Mã permission đã tồn tại");

        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            Code = code,
            Description = dto.Description.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

        await _permissions.AddAsync(permission);
        return (ToDto(permission), null);
    }

    public async Task<(PermissionDto? Result, string? Error)> UpdateAsync(Guid id, UpdatePermissionDto dto)
    {
        var permission = await _permissions.GetByIdAsync(id);
        if (permission is null) return (null, "Không tìm thấy permission");

        if (dto.Code is not null)
        {
            var code = NormalizeCode(dto.Code);
            if (code is null) return (null, "Mã permission không hợp lệ");
            if (await _permissions.CodeExistsAsync(code, id)) return (null, "Mã permission đã tồn tại");
            permission.Code = code;
        }

        if (dto.Description is not null)
        {
            if (string.IsNullOrWhiteSpace(dto.Description)) return (null, "Mô tả không được để trống");
            permission.Description = dto.Description.Trim();
        }

        permission.UpdatedAt = DateTime.UtcNow;
        await _permissions.UpdateAsync(permission);
        return (ToDto(permission), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await _permissions.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy permission");
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format)
    {
        var permissions = await _permissions.SearchAllAsync(q);
        var rows = permissions.Select(p => (IReadOnlyList<string?>) [p.Code, p.Description]);
        return TabularIO.Write(ImportHeaders, rows, format, "Permissions");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Permissions"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Permissions");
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
                if (!TabularIO.TryGetRequired(row, "Description", out var description, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }

                var normalized = NormalizeCode(code);
                if (normalized is null)
                {
                    errors.Add(new ImportRowError(rowNumber, "Mã permission không hợp lệ"));
                    continue;
                }

                var existing = await _permissions.GetByCodeAsync(normalized);
                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreatePermissionDto(normalized, description));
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
                    var (result, error) = await UpdateAsync(existing.Id, new UpdatePermissionDto(normalized, description));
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

    private static string? NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var normalized = code.Trim().ToUpperInvariant();
        return normalized.Length <= 100 ? normalized : null;
    }

    private static PermissionDto ToDto(Permission permission) =>
        new(permission.Id, permission.Code, permission.Description, permission.CreatedAt, permission.UpdatedAt);
}
