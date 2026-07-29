using ExperiencesService.Dto;
using ExperiencesService.Entities;
using ExperiencesService.Messaging;
using ExperiencesService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace ExperiencesService.Services;

public interface IExperienceAppService
{
    Task<List<ExperienceDto>> GetAllAsync(Guid? staffId = null, bool? currentOnly = null);
    Task<PagedResultDto<ExperienceDto>> GetPagedAsync(
        PagedQuery query, Guid? staffId = null, bool? currentOnly = null);
    Task<byte[]> ExportAsync(string? q, TabularFormat format, Guid? staffId = null, bool? currentOnly = null);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<(ExperienceDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(ExperienceDto? Result, string? Error)> CreateAsync(CreateExperienceDto dto);
    Task<(ExperienceDto? Result, string? Error)> UpdateAsync(Guid id, UpdateExperienceDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}

public class ExperienceAppService : IExperienceAppService
{
    public static readonly string[] ImportHeaders =
    [
        "StaffUsername", "Workplace", "Position", "IcuExperienceYears",
        "StartDate", "EndDate", "Description"
    ];

    private readonly IExperienceRepository _experiences;
    private readonly IUsersApiClient _users;

    public ExperienceAppService(IExperienceRepository experiences, IUsersApiClient users)
    {
        _experiences = experiences;
        _users = users;
    }

    public async Task<List<ExperienceDto>> GetAllAsync(Guid? staffId = null, bool? currentOnly = null)
    {
        var list = await _experiences.GetAllAsync(staffId, currentOnly);
        return await MapListAsync(list);
    }

    public async Task<PagedResultDto<ExperienceDto>> GetPagedAsync(
        PagedQuery query, Guid? staffId = null, bool? currentOnly = null)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _experiences.GetPagedAsync(page, pageSize, q, staffId, currentOnly);
        var dtos = await MapListAsync(items.ToList());
        return PagedResultDto<ExperienceDto>.From(
            PagedResult<ExperienceDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format, Guid? staffId = null, bool? currentOnly = null)
    {
        var list = await _experiences.SearchAllAsync(q, staffId, currentOnly);
        var users = await _users.GetAllAsync();
        var userById = users.ToDictionary(u => u.Id);
        var rows = list.Select(x =>
        {
            var username = userById.TryGetValue(x.StaffId, out var u) ? u.Username : null;
            return (IReadOnlyList<string?>)
            [
                username,
                x.Workplace,
                x.Position,
                x.IcuExperienceYears.ToString(),
                x.StartDate.ToString("yyyy-MM-dd"),
                x.EndDate?.ToString("yyyy-MM-dd"),
                x.Description,
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "Experiences");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Experiences"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Experiences");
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
                if (!TabularIO.TryGetRequired(row, "Workplace", out var workplace, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "Position", out var position, out err))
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
                    errors.Add(new ImportRowError(rowNumber, "StartDate không hợp lệ"));
                    continue;
                }

                var user = await _users.GetByUsernameAsync(staffUsername);
                if (user is null)
                {
                    errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy nhân viên '{staffUsername}'"));
                    continue;
                }

                var icuYears = int.TryParse(TabularIO.Get(row, "IcuExperienceYears"), out var y) ? y : 0;
                var description = TabularIO.Get(row, "Description") ?? "";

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

                var place = workplace.Trim();
                var existing = await _experiences.GetByStaffWorkplaceStartDateAsync(user.Id, place, startDate);
                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateExperienceDto(
                        user.Id, place, position.Trim(), icuYears, startDate, endDate, description));
                    if (error is not null) { errors.Add(new ImportRowError(rowNumber, error)); continue; }
                    created++;
                    _ = result;
                }
                else
                {
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateExperienceDto(
                        user.Id, place, position.Trim(), icuYears, startDate, endDate, description));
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

    public async Task<(ExperienceDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var entity = await _experiences.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy kinh nghiệm");
        return (await MapOneAsync(entity), null);
    }

    public async Task<(ExperienceDto? Result, string? Error)> CreateAsync(CreateExperienceDto dto)
    {
        var (workplace, position, description, error) = await ValidateAsync(
            dto.StaffId, dto.Workplace, dto.Position, dto.IcuExperienceYears,
            dto.StartDate, dto.EndDate, dto.Description);
        if (error is not null) return (null, error);

        var entity = new Experience
        {
            Id = Guid.NewGuid(),
            StaffId = dto.StaffId,
            Workplace = workplace!,
            Position = position!,
            IcuExperienceYears = dto.IcuExperienceYears,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Description = description!,
            CreatedAt = DateTime.UtcNow,
        };

        await _experiences.AddAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(ExperienceDto? Result, string? Error)> UpdateAsync(Guid id, UpdateExperienceDto dto)
    {
        var entity = await _experiences.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy kinh nghiệm");

        var (workplace, position, description, error) = await ValidateAsync(
            dto.StaffId, dto.Workplace, dto.Position, dto.IcuExperienceYears,
            dto.StartDate, dto.EndDate, dto.Description);
        if (error is not null) return (null, error);

        entity.StaffId = dto.StaffId;
        entity.Workplace = workplace!;
        entity.Position = position!;
        entity.IcuExperienceYears = dto.IcuExperienceYears;
        entity.StartDate = dto.StartDate;
        entity.EndDate = dto.EndDate;
        entity.Description = description!;

        await _experiences.UpdateAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await _experiences.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy kinh nghiệm");
    }

    private async Task<(string? Workplace, string? Position, string? Description, string? Error)> ValidateAsync(
        Guid staffId,
        string workplace,
        string position,
        int icuExperienceYears,
        DateOnly startDate,
        DateOnly? endDate,
        string? description)
    {
        if (staffId == Guid.Empty)
            return (null, null, null, "Nhân viên không hợp lệ");
        if (await _users.GetByIdAsync(staffId) is null)
            return (null, null, null, "Không tìm thấy nhân viên (StaffId)");

        var place = (workplace ?? "").Trim();
        if (place.Length is 0 or > 150)
            return (null, null, null, "Nơi làm việc không hợp lệ (1–150 ký tự)");

        var pos = (position ?? "").Trim();
        if (pos.Length is 0 or > 100)
            return (null, null, null, "Chức vụ không hợp lệ (1–100 ký tự)");

        if (icuExperienceYears < 0)
            return (null, null, null, "Số năm kinh nghiệm ICU không được âm");

        if (endDate is not null && endDate < startDate)
            return (null, null, null, "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu");

        var desc = (description ?? "").Trim();
        if (desc.Length > 500)
            return (null, null, null, "Mô tả tối đa 500 ký tự");

        return (place, pos, desc, null);
    }

    private async Task<List<ExperienceDto>> MapListAsync(List<Experience> list)
    {
        var names = await _users.GetNameMapAsync();
        return list.Select(x => ToDto(x, names.GetValueOrDefault(x.StaffId))).ToList();
    }

    private async Task<ExperienceDto> MapOneAsync(Experience x)
    {
        var user = await _users.GetByIdAsync(x.StaffId);
        return ToDto(x, user?.FullName);
    }

    private static ExperienceDto ToDto(Experience x, string? staffName)
    {
        var end = x.EndDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var months = (end.Year - x.StartDate.Year) * 12 + (end.Month - x.StartDate.Month);
        if (months < 0) months = 0;

        return new ExperienceDto(
            x.Id,
            x.StaffId,
            staffName,
            x.Workplace,
            x.Position,
            x.IcuExperienceYears,
            x.StartDate,
            x.EndDate,
            x.Description,
            x.EndDate is null,
            months,
            x.CreatedAt);
    }
}
