using System.Globalization;
using CoursesService.Dto;
using CoursesService.Entities;
using CoursesService.Messaging;
using CoursesService.Repositories;
using Shared.ImportExport;
using Shared.Pagination;

namespace CoursesService.Services;

public interface ICourseAppService
{
    Task<List<CourseDto>> GetAllAsync(Guid? staffId = null, byte? courseType = null, byte? status = null);
    Task<PagedResultDto<CourseDto>> GetPagedAsync(
        PagedQuery query, Guid? staffId = null, byte? courseType = null, byte? status = null);
    Task<byte[]> ExportAsync(
        string? q, TabularFormat format, Guid? staffId = null, byte? courseType = null, byte? status = null);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<(CourseDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(CourseDto? Result, string? Error)> CreateAsync(CreateCourseDto dto);
    Task<(CourseDto? Result, string? Error)> UpdateAsync(Guid id, UpdateCourseDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id);
}

public class CourseAppService : ICourseAppService
{
    public static readonly string[] ImportHeaders =
    [
        "StaffUsername", "CourseName", "CourseType", "TrainingProvider",
        "StartDate", "EndDate", "DurationHours", "Location", "Cost",
        "FundingSource", "Result", "Status", "CertificateIssued", "Note"
    ];

    private readonly ICourseRepository _courses;
    private readonly IUsersApiClient _users;

    public CourseAppService(ICourseRepository courses, IUsersApiClient users)
    {
        _courses = courses;
        _users = users;
    }

    public async Task<List<CourseDto>> GetAllAsync(Guid? staffId = null, byte? courseType = null, byte? status = null)
    {
        var list = await _courses.GetAllAsync(staffId, courseType, status);
        return await MapListAsync(list);
    }

    public async Task<PagedResultDto<CourseDto>> GetPagedAsync(
        PagedQuery query, Guid? staffId = null, byte? courseType = null, byte? status = null)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _courses.GetPagedAsync(page, pageSize, q, staffId, courseType, status);
        var dtos = await MapListAsync(items.ToList());
        return PagedResultDto<CourseDto>.From(
            PagedResult<CourseDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(
        string? q, TabularFormat format, Guid? staffId = null, byte? courseType = null, byte? status = null)
    {
        var list = await _courses.SearchAllAsync(q, staffId, courseType, status);
        var users = await _users.GetAllAsync();
        var userById = users.ToDictionary(u => u.Id);
        var rows = list.Select(x =>
        {
            var username = userById.TryGetValue(x.StaffId, out var u) ? u.Username : null;
            return (IReadOnlyList<string?>)
            [
                username,
                x.CourseName,
                ((byte)x.CourseType).ToString(),
                x.TrainingProvider,
                x.StartDate.ToString("yyyy-MM-dd"),
                x.EndDate?.ToString("yyyy-MM-dd"),
                x.DurationHours?.ToString(),
                x.Location,
                x.Cost?.ToString(CultureInfo.InvariantCulture),
                x.FundingSource,
                x.Result,
                ((byte)x.Status).ToString(),
                x.CertificateIssued ? "1" : "0",
                x.Note,
            ];
        });
        return TabularIO.Write(ImportHeaders, rows, format, "Courses");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Courses"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Courses");
        var created = 0;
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
                if (!TabularIO.TryGetRequired(row, "CourseName", out var name, out err))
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

                var courseType = ParseByte(TabularIO.Get(row, "CourseType"), (byte)CourseType.Other);
                var statusValue = ParseByte(TabularIO.Get(row, "Status"), (byte)CourseStatus.Registered);
                var durationHours = ParseNullableInt(TabularIO.Get(row, "DurationHours"));
                var cost = ParseNullableDecimal(TabularIO.Get(row, "Cost"));
                var certificateIssued = ParseBool(TabularIO.Get(row, "CertificateIssued"));

                var (result, error) = await CreateAsync(new CreateCourseDto(
                    user.Id, name, courseType, TabularIO.Get(row, "TrainingProvider"),
                    startDate, endDate, durationHours, TabularIO.Get(row, "Location"),
                    cost, TabularIO.Get(row, "FundingSource"), TabularIO.Get(row, "Result"),
                    statusValue, certificateIssued, TabularIO.Get(row, "Note")));
                if (error is not null) { errors.Add(new ImportRowError(rowNumber, error)); continue; }
                created++;
                _ = result;
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError(rowNumber, ex.Message));
                skipped++;
            }
        }

        return new ImportResult(created, 0, skipped, errors);
    }

    public async Task<(CourseDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var entity = await _courses.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy khoá học");
        return (await MapOneAsync(entity), null);
    }

    public async Task<(CourseDto? Result, string? Error)> CreateAsync(CreateCourseDto dto)
    {
        var (fields, error) = await ValidateAsync(
            dto.StaffId, dto.CourseName, dto.CourseType, dto.TrainingProvider,
            dto.StartDate, dto.EndDate, dto.DurationHours, dto.Location, dto.Cost,
            dto.FundingSource, dto.Result, dto.Status, dto.Note);
        if (error is not null) return (null, error);

        var entity = new Course
        {
            Id = Guid.NewGuid(),
            StaffId = dto.StaffId,
            CourseName = fields.Name,
            CourseType = fields.Type,
            TrainingProvider = fields.TrainingProvider,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            DurationHours = dto.DurationHours,
            Location = fields.Location,
            Cost = dto.Cost,
            FundingSource = fields.FundingSource,
            Result = fields.Result,
            Status = fields.Status,
            CertificateIssued = dto.CertificateIssued,
            Note = fields.Note,
            CreatedAt = DateTime.UtcNow,
        };

        await _courses.AddAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(CourseDto? Result, string? Error)> UpdateAsync(Guid id, UpdateCourseDto dto)
    {
        var entity = await _courses.GetByIdAsync(id);
        if (entity is null) return (null, "Không tìm thấy khoá học");

        var (fields, error) = await ValidateAsync(
            dto.StaffId, dto.CourseName, dto.CourseType, dto.TrainingProvider,
            dto.StartDate, dto.EndDate, dto.DurationHours, dto.Location, dto.Cost,
            dto.FundingSource, dto.Result, dto.Status, dto.Note);
        if (error is not null) return (null, error);

        entity.StaffId = dto.StaffId;
        entity.CourseName = fields.Name;
        entity.CourseType = fields.Type;
        entity.TrainingProvider = fields.TrainingProvider;
        entity.StartDate = dto.StartDate;
        entity.EndDate = dto.EndDate;
        entity.DurationHours = dto.DurationHours;
        entity.Location = fields.Location;
        entity.Cost = dto.Cost;
        entity.FundingSource = fields.FundingSource;
        entity.Result = fields.Result;
        entity.Status = fields.Status;
        entity.CertificateIssued = dto.CertificateIssued;
        entity.Note = fields.Note;

        await _courses.UpdateAsync(entity);
        return (await MapOneAsync(entity), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var deleted = await _courses.DeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy khoá học");
    }

    private async Task<(CourseFields Fields, string? Error)> ValidateAsync(
        Guid staffId,
        string courseName,
        byte courseType,
        string? trainingProvider,
        DateOnly startDate,
        DateOnly? endDate,
        int? durationHours,
        string? location,
        decimal? cost,
        string? fundingSource,
        string? result,
        byte status,
        string? note)
    {
        if (staffId == Guid.Empty)
            return (default, "Nhân viên không hợp lệ");
        if (await _users.GetByIdAsync(staffId) is null)
            return (default, "Không tìm thấy nhân viên (StaffId)");

        var name = (courseName ?? "").Trim();
        if (name.Length is 0 or > 200)
            return (default, "Tên khoá học không hợp lệ (1–200 ký tự)");

        if (!CourseLabels.IsValidType(courseType))
            return (default, "Loại khoá học không hợp lệ (1–7)");
        if (!CourseLabels.IsValidStatus(status))
            return (default, "Trạng thái khoá học không hợp lệ (1–4)");

        if (endDate is not null && endDate < startDate)
            return (default, "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu");

        if (durationHours is < 0 or > 100000)
            return (default, "Thời lượng (giờ) không hợp lệ");
        if (cost is < 0)
            return (default, "Chi phí không hợp lệ");

        var provider = Trim(trainingProvider, 200, out var providerOk);
        if (!providerOk) return (default, "Đơn vị đào tạo tối đa 200 ký tự");

        var loc = Trim(location, 200, out var locOk);
        if (!locOk) return (default, "Địa điểm tối đa 200 ký tự");

        var funding = Trim(fundingSource, 150, out var fundingOk);
        if (!fundingOk) return (default, "Nguồn kinh phí tối đa 150 ký tự");

        var res = Trim(result, 100, out var resOk);
        if (!resOk) return (default, "Kết quả tối đa 100 ký tự");

        var noteValue = Trim(note, 500, out var noteOk);
        if (!noteOk) return (default, "Ghi chú tối đa 500 ký tự");

        return (new CourseFields(
            name, (CourseType)courseType, provider ?? "", loc, funding, res,
            (CourseStatus)status, noteValue), null);
    }

    private async Task<List<CourseDto>> MapListAsync(List<Course> list)
    {
        var names = await _users.GetNameMapAsync();
        return list.Select(x => ToDto(x, names.GetValueOrDefault(x.StaffId))).ToList();
    }

    private async Task<CourseDto> MapOneAsync(Course x)
    {
        var user = await _users.GetByIdAsync(x.StaffId);
        return ToDto(x, user?.FullName);
    }

    private static string? Trim(string? value, int maxLength, out bool valid)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        valid = trimmed is null || trimmed.Length <= maxLength;
        return trimmed;
    }

    private static CourseDto ToDto(Course x, string? staffName)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var isOngoing = x.Status == CourseStatus.InProgress
            || (x.Status != CourseStatus.Cancelled
                && x.Status != CourseStatus.Completed
                && x.StartDate <= today
                && (x.EndDate is null || x.EndDate >= today));

        return new CourseDto(
            x.Id,
            x.StaffId,
            staffName,
            x.CourseName,
            (byte)x.CourseType,
            CourseLabels.TypeOf(x.CourseType),
            x.TrainingProvider,
            x.StartDate,
            x.EndDate,
            x.DurationHours,
            x.Location,
            x.Cost,
            x.FundingSource,
            x.Result,
            (byte)x.Status,
            CourseLabels.StatusOf(x.Status),
            x.CertificateIssued,
            x.Note,
            isOngoing,
            x.CreatedAt);
    }

    private static byte ParseByte(string? raw, byte fallback) =>
        byte.TryParse(raw, out var value) ? value : fallback;

    private static int? ParseNullableInt(string? raw) =>
        int.TryParse(raw, out var value) ? value : null;

    private static decimal? ParseNullableDecimal(string? raw) =>
        decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static bool ParseBool(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var v = raw.Trim().ToLowerInvariant();
        return v is "1" or "true" or "yes" or "x" or "có" or "co";
    }

    private readonly record struct CourseFields(
        string Name,
        CourseType Type,
        string TrainingProvider,
        string? Location,
        string? FundingSource,
        string? Result,
        CourseStatus Status,
        string? Note);
}
