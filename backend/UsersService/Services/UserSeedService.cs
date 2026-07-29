using UsersService.Entities;
using UsersService.Messaging;
using UsersService.Repositories;
using Shared.Auth;

namespace UsersService.Services;

public static class UserSeedService
{
    public static async Task SeedDefaultUsersAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var profiles = scope.ServiceProvider.GetRequiredService<IProfilesApiClient>();
        var roles = scope.ServiceProvider.GetRequiredService<IRolesApiClient>();
        var students = scope.ServiceProvider.GetRequiredService<IStudentApiClient>();
        var positions = scope.ServiceProvider.GetRequiredService<IPositionsApiClient>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        if (await users.CountAsync() > 0)
        {
            foreach (var user in await users.GetAllAsync())
            {
                try { await profiles.EnsureProfileAsync(user.Id, user.FullName, user.Email); }
                catch { /* ProfilesService chưa sẵn sàng */ }

                await EnsureDefaultPositionsAsync(users, roles, positions, user);
            }
            return;
        }

        var defaults = BuildDefaults(config);
        var now = DateTime.UtcNow;
        foreach (var (username, password, email, fullName, roleName) in defaults)
        {
            var role = await roles.GetByNameAsync(roleName);
            if (role is null)
            {
                Console.WriteLine($"[UsersService] Bỏ qua seed user '{username}': chưa có role {roleName}");
                continue;
            }

            int? studentId = null;
            if (roleName == AppRoles.Student)
            {
                var studentList = await students.GetManyAsync();
                studentId = studentList.FirstOrDefault()?.Id;
            }

            var user = new AppUser
            {
                Id = Guid.NewGuid(),
                Username = username,
                Email = email,
                FullName = fullName,
                RoleId = role.Id,
                StudentId = studentId,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                PasswordVersion = Guid.NewGuid().ToString("N"),
                Status = UserStatuses.Active,
                IsLocked = false,
                FailedLoginCount = 0,
                LastPasswordChangedAt = now,
                CreatedAt = now,
            };
            await users.AddAsync(user);
            await AssignDefaultPositionsAsync(users, positions, user.Id, roleName);

            try { await profiles.EnsureProfileAsync(user.Id, fullName, email); }
            catch (Exception ex)
            {
                Console.WriteLine($"[UsersService] Ensure profile '{username}' thất bại: {ex.Message}");
            }
        }

        Console.WriteLine("[UsersService] Đã seed 3 tài khoản mẫu: admin, teacher, student (+ chức vụ mặc định)");
    }

    private static async Task EnsureDefaultPositionsAsync(
        IUserRepository users,
        IRolesApiClient roles,
        IPositionsApiClient positions,
        AppUser user)
    {
        var existing = await users.GetPositionIdsAsync(user.Id);
        if (existing.Count > 0) return;

        var role = await roles.GetByIdAsync(user.RoleId);
        if (role is null) return;
        await AssignDefaultPositionsAsync(users, positions, user.Id, role.Name);
    }

    private static async Task AssignDefaultPositionsAsync(
        IUserRepository users,
        IPositionsApiClient positions,
        Guid userId,
        string roleName)
    {
        var codes = RolePositionDefaults.GetPositionCodes(roleName);
        if (codes.Count == 0) return;

        var resolved = await positions.ResolveByCodesAsync(codes.ToList());
        if (resolved.Count == 0)
        {
            Console.WriteLine($"[UsersService] Chưa gán được chức vụ mặc định cho role {roleName} (Positions trống?)");
            return;
        }

        await users.SetPositionsAsync(userId, resolved.Select(p => p.Id).ToList());
    }

    private static (string Username, string Password, string Email, string FullName, string Role)[] BuildDefaults(
        IConfiguration config)
    {
        static string Get(IConfiguration c, string key, string fallback) =>
            string.IsNullOrWhiteSpace(c[key]) ? fallback : c[key]!.Trim();

        return
        [
            (
                Get(config, "SEED_ADMIN_USERNAME", "admin"),
                Get(config, "SEED_ADMIN_PASSWORD", "Admin@123"),
                Get(config, "SEED_ADMIN_EMAIL", "admin@school.local"),
                "Quản trị viên",
                AppRoles.Admin
            ),
            (
                Get(config, "SEED_TEACHER_USERNAME", "teacher"),
                Get(config, "SEED_TEACHER_PASSWORD", "Teacher@123"),
                Get(config, "SEED_TEACHER_EMAIL", "teacher@school.local"),
                "Giáo viên mẫu",
                AppRoles.Teacher
            ),
            (
                Get(config, "SEED_STUDENT_USERNAME", "student"),
                Get(config, "SEED_STUDENT_PASSWORD", "Student@123"),
                Get(config, "SEED_STUDENT_EMAIL", "student@school.local"),
                "Học viên mẫu",
                AppRoles.Student
            ),
        ];
    }
}
