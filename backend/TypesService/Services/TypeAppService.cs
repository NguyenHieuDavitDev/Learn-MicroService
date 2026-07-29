using Shared.ImportExport;
using Shared.Pagination;
using TypesService.Dto;
using TypesService.Entities;
using TypesService.Repositories;

namespace TypesService.Services;

public interface ITypeAppService
{
    Task<List<TypeDto>> GetAllAsync();
    Task<PagedResultDto<TypeDto>> GetPagedAsync(PagedQuery query);
    Task<(TypeDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(TypeDto? Result, string? Error)> CreateAsync(CreateTypeDto dto);
    Task<(TypeDto? Result, string? Error)> UpdateAsync(Guid id, UpdateTypeDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
    Task<byte[]> ExportAsync(string? q, TabularFormat format);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
}

public class TypeAppService : ITypeAppService
{
    public static readonly string[] ImportHeaders = ["Name", "Description"];

    private readonly ITypeRepository _types;

    public TypeAppService(ITypeRepository types) => _types = types;

    public async Task<List<TypeDto>> GetAllAsync()
    {
        var list = await _types.GetAllAsync();
        return list.Select(ToDto).ToList();
    }

    public async Task<PagedResultDto<TypeDto>> GetPagedAsync(PagedQuery query)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _types.GetPagedAsync(page, pageSize, q);
        return PagedResultDto<TypeDto>.From(
            PagedResult<TypeDto>.Create(items.Select(ToDto).ToList(), page, pageSize, total));
    }

    public async Task<(TypeDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var type = await _types.GetByIdAsync(id);
        return type is null ? (null, "Không tìm thấy loại dữ liệu") : (ToDto(type), null);
    }

    public async Task<(TypeDto? Result, string? Error)> CreateAsync(CreateTypeDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return (null, "Tên loại không được để trống");

        var name = dto.Name.Trim();
        if (name.Length > 150) return (null, "Tên loại tối đa 150 ký tự");
        if (await _types.NameExistsAsync(name))
            return (null, "Tên loại đã tồn tại");

        var description = dto.Description?.Trim() ?? "";
        if (description.Length > 255) return (null, "Mô tả tối đa 255 ký tự");

        var type = new CatalogType
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            CreatedAt = DateTime.UtcNow,
        };

        await _types.AddAsync(type);
        return (ToDto(type), null);
    }

    public async Task<(TypeDto? Result, string? Error)> UpdateAsync(Guid id, UpdateTypeDto dto)
    {
        var type = await _types.GetByIdAsync(id);
        if (type is null) return (null, "Không tìm thấy loại dữ liệu");

        if (dto.Name is not null)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return (null, "Tên loại không được để trống");
            var name = dto.Name.Trim();
            if (name.Length > 150) return (null, "Tên loại tối đa 150 ký tự");
            if (await _types.NameExistsAsync(name, id))
                return (null, "Tên loại đã tồn tại");
            type.Name = name;
        }

        if (dto.Description is not null)
        {
            var description = dto.Description.Trim();
            if (description.Length > 255) return (null, "Mô tả tối đa 255 ký tự");
            type.Description = description;
        }

        type.UpdatedAt = DateTime.UtcNow;
        await _types.UpdateAsync(type);
        return (ToDto(type), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await _types.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy loại dữ liệu");
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format)
    {
        var types = await _types.SearchAllAsync(q);
        var rows = types.Select(t => (IReadOnlyList<string?>) [t.Name, t.Description]);
        return TabularIO.Write(ImportHeaders, rows, format, "Types");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Types"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Types");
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

                var description = TabularIO.Get(row, "Description");
                var existing = await _types.GetByNameAsync(name.Trim());

                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateTypeDto(name, description));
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
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateTypeDto(name, description));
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

    private static TypeDto ToDto(CatalogType t) =>
        new(t.Id, t.Name, t.Description, t.CreatedAt, t.UpdatedAt);
}
