using UsersService.Dto;
using UsersService.Entities;
using UsersService.Messaging;
using UsersService.Repositories;
using Shared.Auth;
using Shared.ImportExport;
using Shared.Pagination;

namespace UsersService.Services;

public interface IUserAppService
{
    Task<(UserDto? Result, string? Error)> VerifyCredentialsAsync(VerifyCredentialsDto dto);
    Task<(UserDto? Result, string? Error)> GetByIdAsync(Guid id);
    Task<List<UserDto>> GetAllAsync();
    Task<PagedResultDto<UserDto>> GetPagedAsync(PagedQuery query);
    Task<byte[]> ExportAsync(string? q, TabularFormat format);
    Task<byte[]> GetImportTemplateAsync(TabularFormat format);
    Task<ImportResult> ImportAsync(Stream stream, TabularFormat format);
    Task<(UserDto? Result, string? Error)> CreateAsync(CreateUserDto dto);
    Task<(UserDto? Result, string? Error)> UpdateAsync(Guid id, UpdateUserDto dto);
    Task<(UserDto? Result, string? Error)> ChangePasswordAsync(Guid id, ChangePasswordDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(Guid id, Guid currentUserId);
    Task<(UserDto? Result, string? Error)> SyncDisplayAsync(Guid id, SyncUserDisplayDto dto);
}

public class UserAppService : IUserAppService
{
    public static readonly string[] ImportHeaders =
        ["Username", "Email", "FullName", "Role", "Password", "Status", "PositionCodes"];

    private const int MaxFailedLogins = 5;

    private readonly IUserRepository _users;
    private readonly IRolesApiClient _roles;
    private readonly IStudentApiClient _students;
    private readonly IProfilesApiClient _profiles;
    private readonly IPositionsApiClient _positions;

    public UserAppService(
        IUserRepository users,
        IRolesApiClient roles,
        IStudentApiClient students,
        IProfilesApiClient profiles,
        IPositionsApiClient positions)
    {
        _users = users;
        _roles = roles;
        _students = students;
        _profiles = profiles;
        _positions = positions;
    }

    public async Task<(UserDto? Result, string? Error)> VerifyCredentialsAsync(VerifyCredentialsDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
            return (null, "Tên đăng nhập và mật khẩu không được để trống");

        var user = await _users.GetByUsernameAsync(dto.Username.Trim());
        if (user is null)
            return (null, "Tên đăng nhập hoặc mật khẩu không đúng");

        if (user.IsLocked)
            return (null, "Tài khoản đã bị khóa do đăng nhập sai nhiều lần");

        if (user.Status != UserStatuses.Active)
            return (null, "Tài khoản đang bị vô hiệu");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedLogins)
                user.IsLocked = true;
            await _users.UpdateAsync(user);

            return user.IsLocked
                ? (null, "Tài khoản đã bị khóa do đăng nhập sai nhiều lần")
                : (null, "Tên đăng nhập hoặc mật khẩu không đúng");
        }

        user.FailedLoginCount = 0;
        user.LastLoginAt = DateTime.UtcNow;
        await _users.UpdateAsync(user);

        return (await MapToDtoAsync(user), null);
    }

    public async Task<(UserDto? Result, string? Error)> GetByIdAsync(Guid id)
    {
        var user = await _users.GetByIdAsync(id);
        return user is null ? (null, "Không tìm thấy tài khoản") : (await MapToDtoAsync(user), null);
    }

    public async Task<List<UserDto>> GetAllAsync()
    {
        var users = await _users.GetAllAsync();
        var result = new List<UserDto>();
        foreach (var user in users)
            result.Add(await MapToDtoAsync(user));
        return result;
    }

    public async Task<PagedResultDto<UserDto>> GetPagedAsync(PagedQuery query)
    {
        var (page, pageSize, q) = query.Normalize();
        var (items, total) = await _users.GetPagedAsync(page, pageSize, q);
        var positionMap = await _users.GetPositionIdsByUserIdsAsync(items.Select(u => u.Id));
        var dtos = new List<UserDto>();
        foreach (var user in items)
            dtos.Add(await MapToDtoAsync(user, positionIds: positionMap.GetValueOrDefault(user.Id)));
        return PagedResultDto<UserDto>.From(
            PagedResult<UserDto>.Create(dtos, page, pageSize, total));
    }

    public async Task<byte[]> ExportAsync(string? q, TabularFormat format)
    {
        var users = await _users.SearchAllAsync(q);
        var positionMap = await _users.GetPositionIdsByUserIdsAsync(users.Select(u => u.Id));
        var allPositions = await _positions.GetAllAsync();
        var positionCodeById = allPositions.ToDictionary(p => p.Id, p => p.Code);

        var rows = new List<IReadOnlyList<string?>>();
        foreach (var user in users)
        {
            var role = await _roles.GetByIdAsync(user.RoleId);
            var posIds = positionMap.GetValueOrDefault(user.Id) ?? [];
            var codes = string.Join(";", posIds
                .Select(id => positionCodeById.GetValueOrDefault(id))
                .Where(c => !string.IsNullOrWhiteSpace(c)));

            rows.Add([
                user.Username,
                user.Email,
                user.FullName,
                role?.Name ?? "",
                "",
                ExportStatus(user),
                codes,
            ]);
        }

        return TabularIO.Write(ImportHeaders, rows, format, "Users");
    }

    public Task<byte[]> GetImportTemplateAsync(TabularFormat format) =>
        Task.FromResult(TabularIO.WriteTemplate(ImportHeaders, format, "Users"));

    public async Task<ImportResult> ImportAsync(Stream stream, TabularFormat format)
    {
        var rows = TabularIO.Read(stream, format, "Users");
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
                if (!TabularIO.TryGetRequired(row, "Username", out var username, out var err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "Email", out var email, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "FullName", out var fullName, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }
                if (!TabularIO.TryGetRequired(row, "Role", out var roleName, out err))
                {
                    errors.Add(new ImportRowError(rowNumber, err!));
                    continue;
                }

                var password = TabularIO.Get(row, "Password");
                var statusRaw = TabularIO.Get(row, "Status");
                var positionCodesRaw = TabularIO.Get(row, "PositionCodes");

                var existing = await _users.GetByUsernameAsync(username.Trim());
                if (existing is null)
                {
                    if (string.IsNullOrWhiteSpace(password))
                    {
                        errors.Add(new ImportRowError(rowNumber, "Password bắt buộc khi tạo mới"));
                        continue;
                    }

                    var positionIds = await ResolvePositionIdsFromCodesAsync(positionCodesRaw);
                    if (positionIds.Error is not null)
                    {
                        errors.Add(new ImportRowError(rowNumber, positionIds.Error));
                        continue;
                    }

                    var (result, error) = await CreateAsync(new CreateUserDto(
                        username.Trim(), email.Trim(), password, fullName.Trim(), roleName.Trim(),
                        null, positionIds.Ids, AutoAssignPositions: false));
                    if (error is not null)
                    {
                        errors.Add(new ImportRowError(rowNumber, error));
                        continue;
                    }

                    if (TryParseStatus(statusRaw, out var status, out var locked))
                    {
                        var updateDto = new UpdateUserDto(
                            null, null, null, status, locked, null, null, null, null, false);
                        await UpdateAsync(result!.Id, updateDto);
                    }

                    created++;
                }
                else
                {
                    var positionIds = await ResolvePositionIdsFromCodesAsync(positionCodesRaw);
                    if (positionIds.Error is not null)
                    {
                        errors.Add(new ImportRowError(rowNumber, positionIds.Error));
                        continue;
                    }

                    byte? status = null;
                    bool? locked = null;
                    if (TryParseStatus(statusRaw, out var parsedStatus, out var parsedLocked))
                    {
                        status = parsedStatus;
                        locked = parsedLocked;
                    }

                    var updateDto = new UpdateUserDto(
                        email.Trim(),
                        fullName.Trim(),
                        roleName.Trim(),
                        status,
                        locked,
                        null,
                        string.IsNullOrWhiteSpace(password) ? null : password,
                        null,
                        positionIds.Ids,
                        false);

                    var (result, error) = await UpdateAsync(existing.Id, updateDto);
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

    public async Task<(UserDto? Result, string? Error)> CreateAsync(CreateUserDto dto)
    {
        var validation = await ValidateNewUserAsync(dto.Username, dto.Email, dto.Password, dto.Role);
        if (validation.Error is not null) return (null, validation.Error);

        var linkError = await ValidateStudentLinkAsync(validation.RoleName!, dto.StudentId);
        if (linkError is not null) return (null, linkError);

        var (positionIds, posError) = await ResolvePositionIdsAsync(
            validation.RoleName!, dto.PositionIds, dto.AutoAssignPositions);
        if (posError is not null) return (null, posError);

        var now = DateTime.UtcNow;
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Username = dto.Username.Trim(),
            Email = dto.Email.Trim(),
            FullName = dto.FullName.Trim(),
            RoleId = validation.RoleId!.Value,
            StudentId = dto.StudentId,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            PasswordVersion = NewPasswordVersion(),
            Status = UserStatuses.Active,
            IsLocked = false,
            FailedLoginCount = 0,
            LastPasswordChangedAt = now,
            CreatedAt = now,
        };

        await _users.AddAsync(user);
        await _users.SetPositionsAsync(user.Id, positionIds);

        try
        {
            await _profiles.EnsureProfileAsync(user.Id, user.FullName, user.Email);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[UsersService] Ensure profile thất bại: {ex.Message}");
        }
        return (await MapToDtoAsync(user, validation.RoleName!), null);
    }

    public async Task<(UserDto? Result, string? Error)> UpdateAsync(Guid id, UpdateUserDto dto)
    {
        var user = await _users.GetByIdAsync(id);
        if (user is null) return (null, "Không tìm thấy tài khoản");

        var roleName = (await _roles.GetByIdAsync(user.RoleId))?.Name ?? "";
        var roleChanged = false;

        if (dto.Email is not null)
        {
            var email = dto.Email.Trim();
            if (await _users.EmailExistsAsync(email, id))
                return (null, "Email đã được sử dụng");
            user.Email = email;
        }

        if (dto.FullName is not null)
            user.FullName = dto.FullName.Trim();

        if (dto.Role is not null)
        {
            var role = await _roles.GetByNameAsync(dto.Role);
            if (role is null || !role.IsActive)
                return (null, "Vai trò không hợp lệ hoặc đã bị vô hiệu");
            user.RoleId = role.Id;
            roleName = role.Name;
            roleChanged = true;
            if (roleName != AppRoles.Student)
                user.StudentId = null;
        }

        if (dto.Status.HasValue)
            user.Status = dto.Status.Value;
        else if (dto.IsActive.HasValue)
            user.Status = dto.IsActive.Value ? UserStatuses.Active : UserStatuses.Inactive;

        if (dto.IsLocked.HasValue)
        {
            user.IsLocked = dto.IsLocked.Value;
            if (!user.IsLocked)
                user.FailedLoginCount = 0;
        }

        if (!string.IsNullOrWhiteSpace(dto.NewPassword))
        {
            var pwdError = ValidatePassword(dto.NewPassword);
            if (pwdError is not null) return (null, pwdError);
            ApplyPasswordChange(user, dto.NewPassword);
        }

        if (roleName == AppRoles.Student)
        {
            var linkError = await ValidateStudentLinkAsync(roleName, dto.StudentId, id);
            if (linkError is not null) return (null, linkError);
            user.StudentId = dto.StudentId;
        }

        await _users.UpdateAsync(user);

        var autoAssign = dto.AutoAssignPositions ?? true;
        if (dto.PositionIds is not null || (roleChanged && autoAssign))
        {
            var existing = await _users.GetPositionIdsAsync(id);
            var (positionIds, posError) = await ResolvePositionIdsAsync(
                roleName,
                dto.PositionIds ?? existing,
                autoAssign && roleChanged,
                mergeWithExisting: dto.PositionIds is null && roleChanged && autoAssign ? existing : null);
            if (posError is not null) return (null, posError);
            await _users.SetPositionsAsync(id, positionIds);
        }

        if (dto.Email is not null || dto.FullName is not null)
        {
            try
            {
                await _profiles.SyncBasicAsync(id, user.FullName, user.Email);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UsersService] Sync profile thất bại: {ex.Message}");
            }
        }

        return (await MapToDtoAsync(user), null);
    }

    public async Task<(UserDto? Result, string? Error)> SyncDisplayAsync(Guid id, SyncUserDisplayDto dto)
    {
        var user = await _users.GetByIdAsync(id);
        if (user is null) return (null, "Không tìm thấy tài khoản");

        if (dto.FullName is not null)
            user.FullName = dto.FullName.Trim();

        if (dto.Email is not null)
        {
            var email = dto.Email.Trim();
            if (await _users.EmailExistsAsync(email, id))
                return (null, "Email đã được sử dụng");
            user.Email = email;
        }

        await _users.UpdateAsync(user);
        return (await MapToDtoAsync(user), null);
    }

    public async Task<(UserDto? Result, string? Error)> ChangePasswordAsync(Guid id, ChangePasswordDto dto)
    {
        var user = await _users.GetByIdAsync(id);
        if (user is null) return (null, "Không tìm thấy tài khoản");

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            return (null, "Mật khẩu hiện tại không đúng");

        var pwdError = ValidatePassword(dto.NewPassword);
        if (pwdError is not null) return (null, pwdError);

        ApplyPasswordChange(user, dto.NewPassword);
        await _users.UpdateAsync(user);
        return (await MapToDtoAsync(user), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id, Guid currentUserId)
    {
        if (id == currentUserId)
            return (false, "Không thể xóa tài khoản đang đăng nhập");

        var user = await _users.GetByIdAsync(id);
        if (user is null) return (false, "Không tìm thấy tài khoản");

        var role = await _roles.GetByIdAsync(user.RoleId);
        if (role?.Name == AppRoles.Admin)
        {
            if (await _users.CountByRoleIdAsync(user.RoleId) <= 1)
                return (false, "Không thể xóa admin cuối cùng");
        }

        var deleted = await _users.SoftDeleteAsync(id);
        return deleted ? (true, null) : (false, "Không tìm thấy tài khoản");
    }

    /// <summary>
    /// Gộp positionIds thủ công + (tuỳ chọn) chức vụ mặc định theo role.
    /// </summary>
    private async Task<(List<Guid> Ids, string? Error)> ResolvePositionIdsAsync(
        string roleName,
        IReadOnlyList<Guid>? requestedIds,
        bool autoAssignFromRole,
        IReadOnlyList<Guid>? mergeWithExisting = null)
    {
        var ids = new HashSet<Guid>();

        if (mergeWithExisting is not null)
        {
            foreach (var id in mergeWithExisting)
                ids.Add(id);
        }

        if (requestedIds is not null)
        {
            foreach (var id in requestedIds)
                ids.Add(id);
        }

        if (autoAssignFromRole)
        {
            var codes = RolePositionDefaults.GetPositionCodes(roleName);
            if (codes.Count > 0)
            {
                var defaults = await _positions.ResolveByCodesAsync(codes.ToList());
                foreach (var p in defaults)
                    ids.Add(p.Id);
            }
        }

        if (ids.Count == 0)
            return ([], null);

        var resolved = await _positions.ResolveAsync(ids.ToList());
        if (resolved.Count != ids.Count)
            return ([], "Một hoặc nhiều chức vụ không tồn tại");

        return (resolved.Select(p => p.Id).ToList(), null);
    }

    private static void ApplyPasswordChange(AppUser user, string newPassword)
    {
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.PasswordVersion = NewPasswordVersion();
        user.LastPasswordChangedAt = DateTime.UtcNow;
        user.FailedLoginCount = 0;
    }

    private static string NewPasswordVersion() => Guid.NewGuid().ToString("N");

    private async Task<string?> ValidateStudentLinkAsync(string roleName, int? studentId, Guid? excludeUserId = null)
    {
        if (!studentId.HasValue)
            return null;

        if (roleName != AppRoles.Student)
            return "Chỉ tài khoản vai trò Học viên mới được gắn hồ sơ học viên";

        var student = await _students.GetByIdAsync(studentId.Value);
        if (student is null)
            return "Không tìm thấy học viên để gắn";

        if (await _users.StudentIdLinkedAsync(studentId.Value, excludeUserId))
            return $"Học viên {student.StudentCode} đã được gắn với tài khoản khác";

        return null;
    }

    private async Task<(string? Error, int? RoleId, string? RoleName)> ValidateNewUserAsync(
        string username, string email, string password, string roleName)
    {
        if (string.IsNullOrWhiteSpace(username)) return ("Tên đăng nhập không được để trống", null, null);
        if (username.Trim().Length > 50) return ("Tên đăng nhập tối đa 50 ký tự", null, null);
        if (string.IsNullOrWhiteSpace(email)) return ("Email không được để trống", null, null);

        var pwdError = ValidatePassword(password);
        if (pwdError is not null) return (pwdError, null, null);

        var role = await _roles.GetByNameAsync(roleName);
        if (role is null || !role.IsActive)
            return ("Vai trò không hợp lệ hoặc đã bị vô hiệu", null, null);

        if (await _users.UsernameExistsAsync(username.Trim()))
            return ("Tên đăng nhập đã tồn tại", null, null);
        if (await _users.EmailExistsAsync(email.Trim()))
            return ("Email đã được sử dụng", null, null);

        return (null, role.Id, role.Name);
    }

    private static string? ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            return "Mật khẩu phải có ít nhất 6 ký tự";
        return null;
    }

    private async Task<UserDto> MapToDtoAsync(AppUser user, string? roleName = null, IReadOnlyList<Guid>? positionIds = null)
    {
        var role = await _roles.GetByIdAsync(user.RoleId);
        roleName ??= role?.Name ?? "Unknown";

        string? studentCode = null;
        string? studentName = null;
        if (user.StudentId.HasValue)
        {
            var student = await _students.GetByIdAsync(user.StudentId.Value);
            if (student is not null)
            {
                studentCode = student.StudentCode;
                studentName = student.FullName;
            }
        }

        positionIds ??= await _users.GetPositionIdsAsync(user.Id);
        var positions = positionIds.Count > 0
            ? await _positions.ResolveAsync(positionIds)
            : [];

        var permissionCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (role?.Permissions is not null)
        {
            foreach (var p in role.Permissions)
                permissionCodes.Add(p.Code);
        }

        foreach (var pos in positions)
        {
            foreach (var p in pos.Permissions ?? [])
                permissionCodes.Add(p.Code);
        }

        var positionItems = positions
            .Select(p => new UserPositionItemDto(p.Id, p.Code, p.Name, p.IsManagement))
            .ToList();

        return new UserDto(
            user.Id, user.Username, user.Email, user.FullName, roleName, user.RoleId,
            user.Status, user.IsLocked, user.FailedLoginCount,
            user.LastLoginAt, user.LastPasswordChangedAt,
            user.CreatedAt, user.UpdatedAt,
            user.StudentId, studentCode, studentName,
            positionIds,
            positionItems,
            permissionCodes.OrderBy(c => c).ToList());
    }

    private async Task<(List<Guid> Ids, string? Error)> ResolvePositionIdsFromCodesAsync(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return ([], null);
        var codes = raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (codes.Count == 0) return ([], null);
        var resolved = await _positions.ResolveByCodesAsync(codes);
        if (resolved.Count != codes.Count)
            return ([], "Một hoặc nhiều mã chức vụ (PositionCodes) không tồn tại");
        return (resolved.Select(p => p.Id).ToList(), null);
    }

    private static string ExportStatus(AppUser user)
    {
        if (user.IsLocked) return "Locked";
        return user.Status == UserStatuses.Active ? "Active" : "Inactive";
    }

    private static bool TryParseStatus(string? raw, out byte status, out bool isLocked)
    {
        status = UserStatuses.Active;
        isLocked = false;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        switch (raw.Trim().ToLowerInvariant())
        {
            case "active":
            case "1":
                status = UserStatuses.Active;
                return true;
            case "inactive":
            case "0":
                status = UserStatuses.Inactive;
                return true;
            case "locked":
                isLocked = true;
                return true;
            default:
                return byte.TryParse(raw, out status);
        }
    }
}
