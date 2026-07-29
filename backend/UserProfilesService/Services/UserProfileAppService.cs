using UserProfilesService.Dto;
using UserProfilesService.Entities;
using UserProfilesService.Messaging;
using UserProfilesService.Repositories;
using Microsoft.AspNetCore.Http;
using Shared.ImportExport;
using Shared.Pagination;

namespace UserProfilesService.Services;

public interface IUserProfileAppService
{
    Task<List<UserProfileDto>> GetAllAsync();
    Task<PagedResultDto<UserProfileDto>> GetPagedAsync(PagedQuery query);
    Task<byte[]> ExportAsync(string? q, TabularFormat format);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<(UserProfileDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<(UserProfileDto? Result, string? Error)> GetByUserIdAsync(Guid userId);
    Task<(UserProfileDto? Result, string? Error)> UpsertByUserIdAsync(Guid userId, UpsertUserProfileDto dto);
    Task<(UserProfileDto? Result, string? Error)> UpdateCvAsync(Guid userId, string? cvLayoutJson, string? cvContentJson);
    Task<(UserProfileDto? Result, string? Error)> UploadAvatarAsync(Guid userId, IFormFile file);
    Task<(UserProfileDto? Result, string? Error)> RemoveAvatarAsync(Guid userId);
    Task EnsureProfileAsync(Guid userId, string fullName, string? email);
    Task SyncBasicAsync(Guid userId, string fullName, string? email);
}

public class UserProfileAppService : IUserProfileAppService
{
    public static readonly string[] ImportHeaders =
    [
        "Username", "FullName", "Email", "PhoneNumber", "DateOfBirth", "Gender",
        "IdentityNumber", "Address", "Nationality", "Ethnicity", "Religion", "MaritalStatus"
    ];

    private readonly IUserProfileRepository _profiles;
    private readonly IUsersApiClient _users;
    private readonly IAvatarStorageService _avatars;

    public UserProfileAppService(
        IUserProfileRepository profiles,
        IUsersApiClient users,
        IAvatarStorageService avatars)
    {
        _profiles = profiles;
        _users = users;
        _avatars = avatars;
    }

    public async Task<List<UserProfileDto>> GetAllAsync()
    {
        var profiles = await _profiles.GetAllAsync();
        var result = new List<UserProfileDto>();
        foreach (var p in profiles)
            result.Add(await MapAsync(p));
        return result;
    }

    public async Task<PagedResultDto<UserProfileDto>> GetPagedAsync(PagedQuery query)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _profiles.GetPagedAsync(page, pageSize, q);
        var dtos = new List<UserProfileDto>();
        foreach (var p in items)
            dtos.Add(await MapAsync(p));
        return PagedResultDto<UserProfileDto>.From(
            PagedResult<UserProfileDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format)
    {
        var profiles = await _profiles.SearchAllAsync(q);
        var rows = new List<IReadOnlyList<string?>>();
        foreach (var p in profiles)
        {
            var username = (await _users.GetByIdAsync(p.UserId))?.Username;
            rows.Add([
                username,
                p.FullName,
                p.Email,
                p.PhoneNumber,
                p.DateOfBirth?.ToString("yyyy-MM-dd"),
                GenderLabel(p.Gender),
                p.IdentityNumber,
                p.Address,
                p.Nationality,
                p.Ethnicity,
                p.Religion,
                MaritalStatusLabel(p.MaritalStatus),
            ]);
        }
        return TabularIO.Write(ImportHeaders, rows, format, "UserProfiles");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "UserProfiles"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "UserProfiles");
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
                var username = TabularIO.Get(row, "Username");
                Guid? userId = null;
                if (!string.IsNullOrWhiteSpace(username))
                {
                    var user = await _users.GetByUsernameAsync(username);
                    if (user is null)
                    {
                        errors.Add(new ImportRowError(rowNumber, $"Không tìm thấy tài khoản '{username}'"));
                        continue;
                    }
                    userId = user.Id;
                }
                else
                {
                    var userIdRaw = TabularIO.Get(row, "UserId");
                    if (string.IsNullOrWhiteSpace(userIdRaw) || !Guid.TryParse(userIdRaw, out var parsed))
                    {
                        errors.Add(new ImportRowError(rowNumber, "Cần Username hoặc UserId hợp lệ"));
                        continue;
                    }
                    userId = parsed;
                }

                if (!TabularIO.TryGetRequired(row, "FullName", out var fullName, out var err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }

                DateOnly? dob = null;
                var dobRaw = TabularIO.Get(row, "DateOfBirth");
                if (!string.IsNullOrWhiteSpace(dobRaw))
                {
                    if (!DateOnly.TryParse(dobRaw, out var parsedDob))
                    {
                        errors.Add(new ImportRowError(rowNumber, "DateOfBirth không hợp lệ (yyyy-MM-dd)"));
                        continue;
                    }
                    dob = parsedDob;
                }

                var dto = new UpsertUserProfileDto(
                    fullName,
                    dob,
                    ParseGender(TabularIO.Get(row, "Gender")),
                    TabularIO.Get(row, "IdentityNumber"),
                    null,
                    null,
                    TabularIO.Get(row, "PhoneNumber"),
                    TabularIO.Get(row, "Email"),
                    TabularIO.Get(row, "Address"),
                    null,
                    null,
                    TabularIO.Get(row, "Nationality"),
                    TabularIO.Get(row, "Ethnicity"),
                    TabularIO.Get(row, "Religion"),
                    ParseMaritalStatus(TabularIO.Get(row, "MaritalStatus")),
                    null,
                    null,
                    null);

                var existing = await _profiles.GetByUserIdAsync(userId.Value);
                var (result, error) = await UpsertByUserIdAsync(userId.Value, dto);
                if (error is not null)
                {
                    errors.Add(new ImportRowError(rowNumber, error));
                    continue;
                }

                if (existing is null) created++;
                else updated++;
                _ = result;
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError(rowNumber, ex.Message));
                skipped++;
            }
        }

        return new ImportResult(created, updated, skipped, errors);
    }

    public async Task<(UserProfileDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var profile = await _profiles.GetByIdAsync(id);
        return profile is null ? (null, "Không tìm thấy hồ sơ") : (await MapAsync(profile), null);
    }

    public async Task<(UserProfileDto? Result, string? Error)> GetByUserIdAsync(Guid userId)
    {
        var profile = await _profiles.GetByUserIdAsync(userId);
        if (profile is not null) return (await MapAsync(profile), null);

        var user = await _users.GetByIdAsync(userId);
        if (user is null) return (null, "Không tìm thấy tài khoản");

        await EnsureProfileAsync(userId, user.FullName, user.Email);
        profile = await _profiles.GetByUserIdAsync(userId);
        return profile is null ? (null, "Không tạo được hồ sơ") : (await MapAsync(profile), null);
    }

    public async Task<(UserProfileDto? Result, string? Error)> UpsertByUserIdAsync(Guid userId, UpsertUserProfileDto dto)
    {
        var user = await _users.GetByIdAsync(userId);
        if (user is null) return (null, "Không tìm thấy tài khoản");

        if (string.IsNullOrWhiteSpace(dto.FullName))
            return (null, "Họ tên không được để trống");

        if (dto.FullName.Trim().Length > 150)
            return (null, "Họ tên tối đa 150 ký tự");

        var identity = NormalizeOptional(dto.IdentityNumber, 20);
        if (identity is not null)
        {
            var existing = await _profiles.GetByUserIdAsync(userId);
            if (await _profiles.IdentityNumberExistsAsync(identity, existing?.Id))
                return (null, "Số CCCD/CMND đã tồn tại");
        }

        var email = NormalizeOptional(dto.Email, 100)?.ToLowerInvariant();
        var phone = NormalizeOptional(dto.PhoneNumber, 20);

        var profile = await _profiles.GetByUserIdAsync(userId);
        if (profile is null)
        {
            profile = new UserProfile
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
            };
            Apply(profile, dto, identity, email, phone);
            await _profiles.AddAsync(profile);
        }
        else
        {
            Apply(profile, dto, identity, email, phone);
            await _profiles.UpdateAsync(profile);
        }

        // Đồng bộ display sang UsersService (không gọi lại Profiles)
        await _users.SyncDisplayAsync(userId, profile.FullName, profile.Email);

        return (await MapAsync(profile, user.Username), null);
    }

    public async Task<(UserProfileDto? Result, string? Error)> UpdateCvAsync(
        Guid userId, string? cvLayoutJson, string? cvContentJson)
    {
        var profile = await _profiles.GetByUserIdAsync(userId);
        if (profile is null) return (null, "Không tìm thấy hồ sơ");

        if (cvLayoutJson is not null)
        {
            var layout = string.IsNullOrWhiteSpace(cvLayoutJson) ? null : cvLayoutJson.Trim();
            if (layout is not null && layout.Length > 500)
                return (null, "CvLayout tối đa 500 ký tự");
            profile.CvLayoutJson = layout;
        }

        if (cvContentJson is not null)
        {
            var content = string.IsNullOrWhiteSpace(cvContentJson) ? null : cvContentJson.Trim();
            if (content is not null && content.Length > 4000)
                return (null, "CvContent tối đa 4000 ký tự");
            profile.CvContentJson = content;
        }

        profile.UpdatedAt = DateTime.UtcNow;
        await _profiles.UpdateAsync(profile);
        return (await MapAsync(profile), null);
    }

    public async Task<(UserProfileDto? Result, string? Error)> UploadAvatarAsync(Guid userId, IFormFile file)
    {
        var user = await _users.GetByIdAsync(userId);
        if (user is null) return (null, "Không tìm thấy tài khoản");

        var (result, getError) = await GetByUserIdAsync(userId);
        if (getError is not null || result is null) return (null, getError ?? "Không tìm thấy hồ sơ");

        var profile = await _profiles.GetByUserIdAsync(userId);
        if (profile is null) return (null, "Không tìm thấy hồ sơ");

        var (relativeUrl, saveError) = await _avatars.SaveAsync(userId, file);
        if (saveError is not null) return (null, saveError);

        profile.AvatarUrl = relativeUrl;
        profile.UpdatedAt = DateTime.UtcNow;
        await _profiles.UpdateAsync(profile);
        return (await MapAsync(profile, user.Username), null);
    }

    public async Task<(UserProfileDto? Result, string? Error)> RemoveAvatarAsync(Guid userId)
    {
        var profile = await _profiles.GetByUserIdAsync(userId);
        if (profile is null) return (null, "Không tìm thấy hồ sơ");

        _avatars.TryDeleteByUrl(profile.AvatarUrl);
        profile.AvatarUrl = null;
        profile.UpdatedAt = DateTime.UtcNow;
        await _profiles.UpdateAsync(profile);
        return (await MapAsync(profile), null);
    }

    public async Task EnsureProfileAsync(Guid userId, string fullName, string? email)
    {
        if (await _profiles.GetByUserIdAsync(userId) is not null)
            return;

        await _profiles.AddAsync(new UserProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FullName = string.IsNullOrWhiteSpace(fullName) ? "Chưa cập nhật" : fullName.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            Nationality = "Việt Nam",
            CreatedAt = DateTime.UtcNow,
        });
    }

    public async Task SyncBasicAsync(Guid userId, string fullName, string? email)
    {
        var profile = await _profiles.GetByUserIdAsync(userId);
        var name = string.IsNullOrWhiteSpace(fullName) ? "Chưa cập nhật" : fullName.Trim();
        var mail = string.IsNullOrWhiteSpace(email) ? null : email.Trim();

        if (profile is null)
        {
            await EnsureProfileAsync(userId, name, mail);
            return;
        }

        profile.FullName = name;
        if (mail is not null) profile.Email = mail;
        await _profiles.UpdateAsync(profile);
    }

    private static void Apply(
        UserProfile profile,
        UpsertUserProfileDto dto,
        string? identity,
        string? email,
        string? phone)
    {
        profile.FullName = dto.FullName.Trim();
        profile.DateOfBirth = dto.DateOfBirth;
        profile.Gender = dto.Gender ?? Genders.Unknown;
        profile.IdentityNumber = identity;
        profile.IdentityIssuedDate = dto.IdentityIssuedDate;
        profile.IdentityIssuedPlace = NormalizeOptional(dto.IdentityIssuedPlace, 150);
        profile.PhoneNumber = phone;
        profile.Email = email;
        profile.Address = NormalizeOptional(dto.Address, 255);
        profile.ProvinceCode = NormalizeOptional(dto.ProvinceCode, 20);
        profile.WardCode = NormalizeOptional(dto.WardCode, 20);
        profile.Nationality = NormalizeOptional(dto.Nationality, 50);
        profile.Ethnicity = NormalizeOptional(dto.Ethnicity, 50);
        profile.Religion = NormalizeOptional(dto.Religion, 50);
        profile.MaritalStatus = dto.MaritalStatus ?? MaritalStatuses.Unknown;
        profile.AvatarUrl = NormalizeOptional(dto.AvatarUrl, 255);
        if (dto.CvLayoutJson is not null)
            profile.CvLayoutJson = string.IsNullOrWhiteSpace(dto.CvLayoutJson)
                ? null
                : NormalizeOptional(dto.CvLayoutJson, 500);
        if (dto.CvContentJson is not null)
            profile.CvContentJson = string.IsNullOrWhiteSpace(dto.CvContentJson)
                ? null
                : NormalizeOptional(dto.CvContentJson, 4000);
        profile.UpdatedAt = DateTime.UtcNow;
    }

    private static string? NormalizeOptional(string? value, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLen ? trimmed : trimmed[..maxLen];
    }

    private async Task<UserProfileDto> MapAsync(UserProfile profile, string? username = null)
    {
        username ??= (await _users.GetByIdAsync(profile.UserId))?.Username;
        return new UserProfileDto(
            profile.Id,
            profile.UserId,
            username,
            profile.FullName,
            profile.DateOfBirth,
            profile.Gender,
            profile.IdentityNumber,
            profile.IdentityIssuedDate,
            profile.IdentityIssuedPlace,
            profile.PhoneNumber,
            profile.Email,
            profile.Address,
            profile.ProvinceCode,
            profile.WardCode,
            profile.Nationality,
            profile.Ethnicity,
            profile.Religion,
            profile.MaritalStatus,
            profile.AvatarUrl,
            profile.CvLayoutJson,
            profile.CvContentJson,
            profile.CreatedAt,
            profile.UpdatedAt);
    }

    private static string GenderLabel(byte gender) => gender switch
    {
        Genders.Male => "Male",
        Genders.Female => "Female",
        Genders.Other => "Other",
        _ => "Unknown",
    };

    private static byte? ParseGender(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return raw.Trim().ToLowerInvariant() switch
        {
            "male" or "nam" or "1" => Genders.Male,
            "female" or "nữ" or "nu" or "2" => Genders.Female,
            "other" or "khác" or "3" => Genders.Other,
            _ => byte.TryParse(raw, out var v) ? v : null,
        };
    }

    private static string MaritalStatusLabel(byte status) => status switch
    {
        MaritalStatuses.Single => "Single",
        MaritalStatuses.Married => "Married",
        MaritalStatuses.Divorced => "Divorced",
        MaritalStatuses.Widowed => "Widowed",
        _ => "Unknown",
    };

    private static byte? ParseMaritalStatus(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return raw.Trim().ToLowerInvariant() switch
        {
            "single" or "độc thân" or "1" => MaritalStatuses.Single,
            "married" or "đã kết hôn" or "2" => MaritalStatuses.Married,
            "divorced" or "ly hôn" or "3" => MaritalStatuses.Divorced,
            "widowed" or "góa" or "4" => MaritalStatuses.Widowed,
            _ => byte.TryParse(raw, out var v) ? v : null,
        };
    }
}
