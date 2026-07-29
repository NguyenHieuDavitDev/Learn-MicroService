using ResearchWorksService.Dto;
using ResearchWorksService.Entities;
using ResearchWorksService.Messaging;
using ResearchWorksService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace ResearchWorksService.Services;

public interface IResearchWorkAppService
{
    Task<List<ResearchWorkDto>> GetAllAsync(Guid? staffId = null, byte? researchType = null);
    Task<PagedResultDto<ResearchWorkDto>> GetPagedAsync(
        PagedQuery query, Guid? staffId = null, byte? researchType = null);
    Task<byte[]> ExportAsync(string? q, TabularFormat format, Guid? staffId = null, byte? researchType = null);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<(ResearchWorkDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(ResearchWorkDto? Result, string? Error)> CreateAsync(CreateResearchWorkDto dto);
    Task<(ResearchWorkDto? Result, string? Error)> UpdateAsync(Guid id, UpdateResearchWorkDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}

public class ResearchWorkAppService : IResearchWorkAppService
{
    public static readonly string[] ImportHeaders =
    [
        "StaffUsername", "Title", "Year", "ResearchType", "Role",
        "Organization", "PublishedDate", "Description", "FileUrl"
    ];

    private readonly IResearchWorkRepository _works;
    private readonly IUsersApiClient _users;

    public ResearchWorkAppService(IResearchWorkRepository works, IUsersApiClient users)
    {
        _works = works;
        _users = users;
    }

    public async Task<List<ResearchWorkDto>> GetAllAsync(Guid? staffId = null, byte? researchType = null)
    {
        var list = await _works.GetAllAsync(staffId, researchType);
        return await MapListAsync(list);
    }

    public async Task<PagedResultDto<ResearchWorkDto>> GetPagedAsync(
        PagedQuery query, Guid? staffId = null, byte? researchType = null)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _works.GetPagedAsync(page, pageSize, q, staffId, researchType);
        var dtos = await MapListAsync(items.ToList());
        return PagedResultDto<ResearchWorkDto>.From(
            PagedResult<ResearchWorkDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format, Guid? staffId = null, byte? researchType = null)
    {
        var list = await _works.SearchAllAsync(q, staffId, researchType);
        var users = await _users.GetAllAsync();
        var userById = users.ToDictionary(u => u.Id);
        var rows = list.Select(x =>
        {
            var username = userById.TryGetValue(x.StaffId, out var u) ? u.Username : null;
            return (IReadOnlyList<string?>)
            [
                username,
                x.Title,
                x.PublishedDate?.Year.ToString(),
                ((byte)x.ResearchType).ToString(),
                x.Role,
                x.Organization,
                x.PublishedDate?.ToString("yyyy-MM-dd"),
                x.Description,
                x.FileUrl,
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "ResearchWorks");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "ResearchWorks"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "ResearchWorks");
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
                if (!TabularIO.TryGetRequired(row, "Title", out var title, out err))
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

                int? year = null;
                var yearRaw = TabularIO.Get(row, "Year");
                if (!string.IsNullOrWhiteSpace(yearRaw))
                {
                    if (!int.TryParse(yearRaw, out var parsedYear))
                    {
                        errors.Add(new ImportRowError(rowNumber, "Year không hợp lệ"));
                        continue;
                    }
                    year = parsedYear;
                }

                DateOnly? publishedDate = null;
                var publishedRaw = TabularIO.Get(row, "PublishedDate");
                if (!string.IsNullOrWhiteSpace(publishedRaw))
                {
                    if (!DateOnly.TryParse(publishedRaw, out var parsedDate))
                    {
                        errors.Add(new ImportRowError(rowNumber, "PublishedDate không hợp lệ"));
                        continue;
                    }
                    publishedDate = parsedDate;
                    year ??= parsedDate.Year;
                }

                var researchType = ParseByte(TabularIO.Get(row, "ResearchType"), (byte)ResearchType.Other);
                var role = TabularIO.Get(row, "Role");
                var organization = TabularIO.Get(row, "Organization");
                var description = TabularIO.Get(row, "Description");
                var fileUrl = TabularIO.Get(row, "FileUrl");

                var titleTrimmed = title.Trim();
                var existing = await _works.GetByStaffTitleYearAsync(user.Id, titleTrimmed, year);
                if (existing is null)
                {
                    var (result, error) = await CreateAsync(new CreateResearchWorkDto(
                        user.Id, titleTrimmed, researchType, role, organization, publishedDate, description, fileUrl));
                    if (error is not null) { errors.Add(new ImportRowError(rowNumber, error)); continue; }
                    created++;
                    _ = result;
                }
                else
                {
                    var (result, error) = await UpdateAsync(existing.Id, new UpdateResearchWorkDto(
                        user.Id, titleTrimmed, researchType, role, organization, publishedDate, description, fileUrl));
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

    public async Task<(ResearchWorkDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var entity = await _works.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy công trình nghiên cứu");
        return (await MapOneAsync(entity), null);
    }

    public async Task<(ResearchWorkDto? Result, string? Error)> CreateAsync(CreateResearchWorkDto dto)
    {
        var (title, role, org, description, fileUrl, type, error) = await ValidateAsync(
            dto.StaffId, dto.Title, dto.ResearchType, dto.Role, dto.Organization,
            dto.PublishedDate, dto.Description, dto.FileUrl);
        if (error is not null) return (null, error);

        var entity = new ResearchWork
        {
            Id = Guid.NewGuid(),
            StaffId = dto.StaffId,
            Title = title!,
            ResearchType = type,
            Role = role!,
            Organization = org!,
            PublishedDate = dto.PublishedDate,
            Description = description!,
            FileUrl = fileUrl,
            CreatedAt = DateTime.UtcNow,
        };

        await _works.AddAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(ResearchWorkDto? Result, string? Error)> UpdateAsync(Guid id, UpdateResearchWorkDto dto)
    {
        var entity = await _works.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy công trình nghiên cứu");

        var (title, role, org, description, fileUrl, type, error) = await ValidateAsync(
            dto.StaffId, dto.Title, dto.ResearchType, dto.Role, dto.Organization,
            dto.PublishedDate, dto.Description, dto.FileUrl);
        if (error is not null) return (null, error);

        entity.StaffId = dto.StaffId;
        entity.Title = title!;
        entity.ResearchType = type;
        entity.Role = role!;
        entity.Organization = org!;
        entity.PublishedDate = dto.PublishedDate;
        entity.Description = description!;
        entity.FileUrl = fileUrl;

        await _works.UpdateAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await _works.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy công trình nghiên cứu");
    }

    private async Task<(string? Title, string? Role, string? Organization, string? Description, string? FileUrl, ResearchType Type, string? Error)> ValidateAsync(
        Guid staffId,
        string title,
        byte researchType,
        string? role,
        string? organization,
        DateOnly? publishedDate,
        string? description,
        string? fileUrl)
    {
        if (staffId == Guid.Empty)
            return (null, null, null, null, null, default, "Nhân viên không hợp lệ");
        if (await _users.GetByIdAsync(staffId) is null)
            return (null, null, null, null, null, default, "Không tìm thấy nhân viên (StaffId)");

        var name = (title ?? "").Trim();
        if (name.Length is 0 or > 255)
            return (null, null, null, null, null, default, "Tên công trình không hợp lệ (1–255 ký tự)");

        if (!ResearchWorkLabels.IsValidType(researchType))
            return (null, null, null, null, null, default, "Loại công trình không hợp lệ (1–5)");

        var roleName = (role ?? "").Trim();
        if (roleName.Length > 100)
            return (null, null, null, null, null, default, "Vai trò tối đa 100 ký tự");

        var org = (organization ?? "").Trim();
        if (org.Length > 150)
            return (null, null, null, null, null, default, "Cơ quan / tạp chí tối đa 150 ký tự");

        if (publishedDate is not null && publishedDate > DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)))
            return (null, null, null, null, null, default, "Ngày công bố không hợp lệ");

        var desc = (description ?? "").Trim();
        if (desc.Length > 500)
            return (null, null, null, null, null, default, "Mô tả tối đa 500 ký tự");

        var url = string.IsNullOrWhiteSpace(fileUrl) ? null : fileUrl.Trim();
        if (url is { Length: > 255 })
            return (null, null, null, null, null, default, "URL file tối đa 255 ký tự");

        return (name, roleName, org, desc, url, (ResearchType)researchType, null);
    }

    private async Task<List<ResearchWorkDto>> MapListAsync(List<ResearchWork> list)
    {
        var names = await _users.GetNameMapAsync();
        return list.Select(x => ToDto(x, names.GetValueOrDefault(x.StaffId))).ToList();
    }

    private async Task<ResearchWorkDto> MapOneAsync(ResearchWork x)
    {
        var user = await _users.GetByIdAsync(x.StaffId);
        return ToDto(x, user?.FullName);
    }

    private static ResearchWorkDto ToDto(ResearchWork x, string? staffName) =>
        new(
            x.Id,
            x.StaffId,
            staffName,
            x.Title,
            (byte)x.ResearchType,
            ResearchWorkLabels.TypeOf(x.ResearchType),
            x.Role,
            x.Organization,
            x.PublishedDate,
            x.Description,
            x.FileUrl,
            x.CreatedAt);

    private static byte ParseByte(string? raw, byte fallback) =>
        byte.TryParse(raw, out var value) ? value : fallback;
}
