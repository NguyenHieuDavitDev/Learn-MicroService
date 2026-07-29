using RolesService.Entities;
using RolesService.Messaging;
using RolesService.Repositories;
using Shared.Auth;

namespace RolesService.Services;

public static class RoleSeedService
{
    private static readonly (string Name, string Description)[] Defaults =
    [
        (AppRoles.Admin, "Quản trị viên — toàn quyền hệ thống"),
        (AppRoles.Teacher, "Giáo viên — quản lý học viên và lớp học"),
        (AppRoles.Student, "Học viên — chỉ xem dữ liệu"),
    ];

    public static async Task SeedDefaultRolesAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<IRoleRepository>();

        if (await roles.CountAsync() == 0)
        {
            foreach (var (name, description) in Defaults)
            {
                await roles.AddAsync(new AppRole
                {
                    Name = name,
                    Description = description,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                });
            }

            Console.WriteLine("[RolesService] Đã seed 3 vai trò: Admin, Teacher, Student");
        }

        await SeedDefaultRolePermissionsAsync(scope.ServiceProvider);
    }

    /// <summary>
    /// Gán permission mặc định theo thao tác Xem/Thêm/Sửa/Xóa nếu role chưa có quyền nào.
    /// </summary>
    private static async Task SeedDefaultRolePermissionsAsync(IServiceProvider sp)
    {
        var roles = sp.GetRequiredService<IRoleRepository>();
        var permissions = sp.GetRequiredService<IPermissionsApiClient>();

        List<ExternalPermissionDto> catalog = [];
        for (var attempt = 1; attempt <= 15; attempt++)
        {
            catalog = await permissions.GetAllAsync();
            if (catalog.Count > 0) break;
            Console.WriteLine($"[RolesService] Chờ PermissionsService seed ({attempt}/15)...");
            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        if (catalog.Count == 0)
        {
            Console.WriteLine("[RolesService] Không seed được quyền mặc định — PermissionsService trống");
            return;
        }

        var byCode = catalog.ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);

        Guid? IdOf(string code) => byCode.TryGetValue(code, out var p) ? p.Id : null;

        List<Guid> Ids(params string[] codes) =>
            codes.Select(IdOf).Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();

        List<Guid> ResourceActions(string resource, params string[] actions) =>
            Ids(actions.Select(a => AppPermissions.Code(resource, a)).ToArray());

        List<Guid> AllFor(params string[] resources) =>
            resources.SelectMany(r => ResourceActions(r, AppPermissions.Actions.All)).Distinct().ToList();

        var adminIds = catalog.Select(p => p.Id).ToList();
        var teacherIds = AllFor(
                AppPermissions.Resources.Student,
                AppPermissions.Resources.Class)
            .Concat(ResourceActions(AppPermissions.Resources.Audit, AppPermissions.Actions.View))
            .Concat(ResourceActions(AppPermissions.Resources.Profile, AppPermissions.Actions.View, AppPermissions.Actions.Update))
            .Concat(ResourceActions(AppPermissions.Resources.Session, AppPermissions.Actions.View, AppPermissions.Actions.Delete))
            .Distinct()
            .ToList();

        var studentIds = ResourceActions(AppPermissions.Resources.Student, AppPermissions.Actions.View)
            .Concat(ResourceActions(AppPermissions.Resources.Class, AppPermissions.Actions.View))
            .Concat(ResourceActions(AppPermissions.Resources.Profile, AppPermissions.Actions.View, AppPermissions.Actions.Update))
            .Concat(ResourceActions(AppPermissions.Resources.Session, AppPermissions.Actions.View))
            .Distinct()
            .ToList();

        var map = new Dictionary<string, List<Guid>>(StringComparer.OrdinalIgnoreCase)
        {
            [AppRoles.Admin] = adminIds,
            [AppRoles.Teacher] = teacherIds,
            [AppRoles.Student] = studentIds,
        };

        foreach (var (roleName, permissionIds) in map)
        {
            var role = await roles.GetByNameAsync(roleName);
            if (role is null || permissionIds.Count == 0) continue;

            var existing = await roles.GetPermissionIdsAsync(role.Id);
            if (existing.Count > 0) continue;

            await roles.SetPermissionsAsync(role.Id, permissionIds);
            Console.WriteLine($"[RolesService] Gán {permissionIds.Count} permission mặc định cho {roleName}");
        }
    }
}
