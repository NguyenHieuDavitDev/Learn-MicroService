using DepartmentsService.Dto;
using DepartmentsService.Entities;
using DepartmentsService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace DepartmentsService.Services;

public interface IDepartmentAppService
{
    Task<List<DepartmentDto>> GetAllAsync();
    Task<PagedResultDto<DepartmentDto>> GetPagedAsync(PagedQuery query);
    Task<List<DepartmentTreeNodeDto>> GetTreeAsync();
    Task<(DepartmentDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(DepartmentDto? Result, string? Error)> GetByCodeAsync(string code);
    Task<(DepartmentDto? Result, string? Error)> CreateAsync(CreateDepartmentDto dto);
    Task<(DepartmentDto? Result, string? Error)> UpdateAsync(Guid id, UpdateDepartmentDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
    Task<byte[]> ExportAsync(string? q, TabularFormat format);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
}

public class DepartmentAppService : IDepartmentAppService
{
    public static readonly string[] ImportHeaders = ["Code", "Name", "Description", "ParentCode"];

    private readonly IDepartmentRepository _departments;

    public DepartmentAppService(IDepartmentRepository departments) => _departments = departments;

    public async Task<List<DepartmentDto>> GetAllAsync()
    {
        var all = await _departments.GetAllAsync();
        return all.Select(d => ToDto(d, all)).ToList();
    }

    public async Task<PagedResultDto<DepartmentDto>> GetPagedAsync(PagedQuery query)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _departments.GetPagedAsync(page, pageSize, q);
        var all = await _departments.GetAllAsync();
        var dtos = items.Select(d => ToDto(d, all)).ToList();
        return PagedResultDto<DepartmentDto>.From(PagedResult<DepartmentDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<List<DepartmentTreeNodeDto>> GetTreeAsync()
    {
        var all = await _departments.GetAllAsync();
        return BuildTree(all, parentId: null);
    }

    public async Task<(DepartmentDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var all = await _departments.GetAllAsync();
        var department = all.FirstOrDefault(d => d.Id == id);
        return department is null ? (null, "Không tìm thấy phòng ban") : (ToDto(department, all), null);
    }

    public async Task<(DepartmentDto? Result, string? Error)> GetByCodeAsync(string code)
    {
        var normalized = NormalizeCode(code);
        if (normalized is null) return (null, "Mã phòng ban không hợp lệ");

        var all = await _departments.GetAllAsync();
        var department = all.FirstOrDefault(d => d.Code == normalized);
        return department is null ? (null, "Không tìm thấy phòng ban") : (ToDto(department, all), null);
    }

    public async Task<(DepartmentDto? Result, string? Error)> CreateAsync(CreateDepartmentDto dto)
    {
        var code = NormalizeCode(dto.Code);
        if (code is null) return (null, "Mã phòng ban không hợp lệ");
        if (string.IsNullOrWhiteSpace(dto.Name)) return (null, "Tên phòng ban không được để trống");
        if (await _departments.CodeExistsAsync(code)) return (null, "Mã phòng ban đã tồn tại");

        if (dto.ParentId.HasValue)
        {
            if (!await _departments.ExistsAsync(dto.ParentId.Value))
                return (null, "Phòng ban cha không tồn tại");
        }

        var department = new Department
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = dto.Name.Trim(),
            ParentId = dto.ParentId,
            Phone = NormalizeOptional(dto.Phone, 20),
            Location = NormalizeOptional(dto.Location, 255),
            CreatedAt = DateTime.UtcNow,
        };

        await _departments.AddAsync(department);
        var all = await _departments.GetAllAsync();
        return (ToDto(department, all), null);
    }

    public async Task<(DepartmentDto? Result, string? Error)> UpdateAsync(Guid id, UpdateDepartmentDto dto)
    {
        var department = await _departments.GetByIdAsync(id);
        if (department is null) return (null, "Không tìm thấy phòng ban");

        if (dto.Code is not null)
        {
            var code = NormalizeCode(dto.Code);
            if (code is null) return (null, "Mã phòng ban không hợp lệ");
            if (await _departments.CodeExistsAsync(code, id)) return (null, "Mã phòng ban đã tồn tại");
            department.Code = code;
        }

        if (dto.Name is not null)
        {
            if (string.IsNullOrWhiteSpace(dto.Name)) return (null, "Tên phòng ban không được để trống");
            department.Name = dto.Name.Trim();
        }

        if (dto.UpdateParent)
        {
            if (dto.ParentId is null)
            {
                department.ParentId = null;
            }
            else
            {
                if (dto.ParentId.Value == id)
                    return (null, "Không thể chọn chính phòng ban làm phòng cha");

                if (!await _departments.ExistsAsync(dto.ParentId.Value))
                    return (null, "Phòng ban cha không tồn tại");

                var all = await _departments.GetAllAsync();
                if (WouldCreateCycle(all, id, dto.ParentId.Value))
                    return (null, "Không thể chọn phòng con làm phòng cha (vòng lặp cây)");

                department.ParentId = dto.ParentId;
            }
        }

        if (dto.Phone is not null)
            department.Phone = NormalizeOptional(dto.Phone, 20);

        if (dto.Location is not null)
            department.Location = NormalizeOptional(dto.Location, 255);

        department.UpdatedAt = DateTime.UtcNow;
        await _departments.UpdateAsync(department);

        var refreshed = await _departments.GetAllAsync();
        return (ToDto(department, refreshed), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var department = await _departments.GetByIdAsync(id);
        if (department is null) return (false, "Không tìm thấy phòng ban");

        if (await _departments.CountChildrenAsync(id) > 0)
            return (false, "Không thể xóa phòng ban còn phòng con — hãy chuyển hoặc xóa phòng con trước");

        var deleted = await _departments.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy phòng ban");
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format)
    {
        var departments = await _departments.SearchAllAsync(q);
        var all = await _departments.GetAllAsync();
        var codeById = all.ToDictionary(d => d.Id, d => d.Code);
        var rows = departments.Select(d =>
        {
            var parentCode = d.ParentId.HasValue && codeById.TryGetValue(d.ParentId.Value, out var pc) ? pc : null;
            return (IReadOnlyList<string?>) [d.Code, d.Name, d.Location, parentCode];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "Departments");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Departments"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Departments");
        var created = 0;
        var updated = 0;
        var skipped = 0;
        var errors = new List<ImportRowError>();

        var pending = new List<(int RowNumber, string Code, string Name, string? Description, string? ParentCode)>();
        for (var i = 0; i < rows.Count; i++)
        {
            var rowNumber = i + 2;
            var row = rows[i];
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
                errors.Add(new ImportRowError(rowNumber, "Mã phòng ban không hợp lệ"));
                continue;
            }

            pending.Add((
                rowNumber,
                normalized,
                name.Trim(),
                TabularIO.Get(row, "Description"),
                NormalizeCode(TabularIO.Get(row, "ParentCode"))));
        }

        var knownCodes = new HashSet<string>(
            (await _departments.GetAllAsync()).Select(d => d.Code),
            StringComparer.OrdinalIgnoreCase);

        while (pending.Count > 0)
        {
            var progress = false;
            var nextPass = new List<(int RowNumber, string Code, string Name, string? Description, string? ParentCode)>();

            foreach (var item in pending)
            {
                if (item.ParentCode is not null &&
                    !knownCodes.Contains(item.ParentCode) &&
                    !string.Equals(item.ParentCode, item.Code, StringComparison.OrdinalIgnoreCase))
                {
                    nextPass.Add(item);
                    continue;
                }

                if (item.ParentCode is not null &&
                    string.Equals(item.ParentCode, item.Code, StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add(new ImportRowError(item.RowNumber, "Không thể chọn chính phòng ban làm phòng cha (vòng lặp cây)"));
                    skipped++;
                    continue;
                }

                try
                {
                    Guid? parentId = null;
                    if (item.ParentCode is not null)
                    {
                        var parent = await _departments.GetByCodeAsync(item.ParentCode);
                        if (parent is null)
                        {
                            nextPass.Add(item);
                            continue;
                        }
                        parentId = parent.Id;
                    }

                    var existing = await _departments.GetByCodeAsync(item.Code);
                    if (existing is null)
                    {
                        var (result, error) = await CreateAsync(new CreateDepartmentDto(
                            item.Code, item.Name, parentId, null, item.Description));
                        if (error is not null)
                        {
                            errors.Add(new ImportRowError(item.RowNumber, error));
                            continue;
                        }
                        created++;
                        _ = result;
                    }
                    else
                    {
                        var all = await _departments.GetAllAsync();
                        if (parentId.HasValue && WouldCreateCycle(all, existing.Id, parentId.Value))
                        {
                            errors.Add(new ImportRowError(item.RowNumber, "Không thể chọn phòng con làm phòng cha (vòng lặp cây)"));
                            skipped++;
                            continue;
                        }

                        var (result, error) = await UpdateAsync(existing.Id, new UpdateDepartmentDto(
                            item.Code, item.Name, parentId, UpdateParent: true, Phone: null, Location: item.Description));
                        if (error is not null)
                        {
                            errors.Add(new ImportRowError(item.RowNumber, error));
                            continue;
                        }
                        updated++;
                        _ = result;
                    }

                    knownCodes.Add(item.Code);
                    progress = true;
                }
                catch (Exception ex)
                {
                    errors.Add(new ImportRowError(item.RowNumber, ex.Message));
                    skipped++;
                }
            }

            if (!progress)
            {
                foreach (var item in nextPass)
                {
                    var reason = item.ParentCode is null
                        ? "Không thể xử lý dòng import"
                        : $"Không tìm thấy phòng ban cha '{item.ParentCode}' hoặc phát hiện vòng lặp cây";
                    errors.Add(new ImportRowError(item.RowNumber, reason));
                    skipped++;
                }
                break;
            }

            pending = nextPass;
        }

        return new ImportResult(created, updated, skipped, errors);
    }

    private static bool WouldCreateCycle(List<Department> all, Guid nodeId, Guid newParentId)
    {
        var byId = all.ToDictionary(d => d.Id);
        var current = newParentId;
        while (true)
        {
            if (current == nodeId) return true;
            if (!byId.TryGetValue(current, out var parent) || parent.ParentId is null)
                return false;
            current = parent.ParentId.Value;
        }
    }

    private static List<DepartmentTreeNodeDto> BuildTree(List<Department> all, Guid? parentId)
    {
        return all
            .Where(d => d.ParentId == parentId)
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentTreeNodeDto(
                d.Id,
                d.Code,
                d.Name,
                d.ParentId,
                d.Phone,
                d.Location,
                d.CreatedAt,
                d.UpdatedAt,
                BuildTree(all, d.Id)))
            .ToList();
    }

    private static DepartmentDto ToDto(Department d, List<Department> all)
    {
        var parentName = d.ParentId.HasValue
            ? all.FirstOrDefault(x => x.Id == d.ParentId)?.Name
            : null;
        var childCount = all.Count(x => x.ParentId == d.Id);
        return new DepartmentDto(
            d.Id, d.Code, d.Name, d.ParentId, parentName,
            d.Phone, d.Location, d.CreatedAt, d.UpdatedAt, childCount);
    }

    private static string? NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var normalized = code.Trim().ToUpperInvariant().Replace(' ', '_');
        return normalized.Length <= 50 ? normalized : null;
    }

    private static string? NormalizeOptional(string? value, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLen ? trimmed : trimmed[..maxLen];
    }
}
