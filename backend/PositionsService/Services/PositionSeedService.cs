using PositionsService.Dto;
using PositionsService.Repositories;
using Shared.Auth;

namespace PositionsService.Services;

public static class PositionSeedService
{
    private static readonly (string Code, string Name, string Description, int Level, bool IsManagement, string DefaultRole)[] Defaults =
    [
        ("DIRECTOR", "Giám đốc", "Giám đốc trung tâm — có thể kiêm giảng viên", 1, true, AppRoles.Admin),
        ("LECTURER", "Giảng viên", "Giảng viên giảng dạy tại trung tâm", 5, false, AppRoles.Teacher),
        ("LEARNER", "Học viên", "Học viên theo học tại trung tâm", 10, false, AppRoles.Student),
    ];

    public static async Task SeedDefaultPositionsAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPositionRepository>();
        var app = scope.ServiceProvider.GetRequiredService<IPositionAppService>();

        var created = 0;
        foreach (var (code, name, description, level, isManagement, defaultRole) in Defaults)
        {
            if (await repository.CodeExistsAsync(code))
            {
                // Cập nhật DefaultRoleName nếu thiếu
                var existing = await repository.GetByCodeAsync(code);
                if (existing is not null && string.IsNullOrWhiteSpace(existing.DefaultRoleName))
                {
                    await app.UpdateAsync(existing.Id, new UpdatePositionDto(DefaultRoleName: defaultRole));
                }
                continue;
            }

            var (result, error) = await app.CreateAsync(new CreatePositionDto(
                code, name, description, level, isManagement, defaultRole));
            if (result is not null) created++;
            else Console.WriteLine($"[PositionsService] Seed {code} thất bại: {error}");
        }

        if (created > 0)
            Console.WriteLine($"[PositionsService] Đã seed {created} chức vụ mẫu");

        await SeedDefaultPositionPermissionsAsync(scope.ServiceProvider);
    }

    private static async Task SeedDefaultPositionPermissionsAsync(IServiceProvider sp)
    {
        var permissions = sp.GetRequiredService<Messaging.IPermissionsApiClient>();
        var repository = sp.GetRequiredService<IPositionRepository>();
        var app = sp.GetRequiredService<IPositionAppService>();

        List<Messaging.ExternalPermissionDto> catalog = [];
        for (var attempt = 1; attempt <= 15; attempt++)
        {
            catalog = await permissions.GetAllAsync();
            if (catalog.Count > 0) break;
            Console.WriteLine($"[PositionsService] Chờ PermissionsService seed ({attempt}/15)...");
            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        if (catalog.Count == 0)
        {
            Console.WriteLine("[PositionsService] Không seed được quyền chức vụ — PermissionsService trống");
            return;
        }

        var byCode = catalog.ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);
        Guid[] Ids(params string[] codes) =>
            codes.Where(byCode.ContainsKey).Select(c => byCode[c].Id).ToArray();

        IEnumerable<string> ResourceActions(string resource, params string[] actions) =>
            actions.Select(a => AppPermissions.Code(resource, a));

        List<Guid> AllOf(params string[] resources) =>
            resources.SelectMany(r => ResourceActions(r, AppPermissions.Actions.All)).Distinct()
                .Where(byCode.ContainsKey).Select(c => byCode[c].Id).ToList();

        var directorPerms = AllOf(
            AppPermissions.Resources.Student,
            AppPermissions.Resources.Class,
            AppPermissions.Resources.User,
            AppPermissions.Resources.Profile,
            AppPermissions.Resources.Contract,
            AppPermissions.Resources.Insurance,
            AppPermissions.Resources.Certificate,
            AppPermissions.Resources.Experience,
            AppPermissions.Resources.Research,
            AppPermissions.Resources.Department,
            AppPermissions.Resources.Position,
            AppPermissions.Resources.Type)
            .Concat(Ids(
                AppPermissions.Code(AppPermissions.Resources.Audit, AppPermissions.Actions.View),
                AppPermissions.Code(AppPermissions.Resources.Session, AppPermissions.Actions.View)))
            .Distinct().ToList();

        var lecturerPerms = AllOf(
                AppPermissions.Resources.Student,
                AppPermissions.Resources.Class)
            .Concat(Ids(
                AppPermissions.Code(AppPermissions.Resources.Profile, AppPermissions.Actions.View),
                AppPermissions.Code(AppPermissions.Resources.Profile, AppPermissions.Actions.Update),
                AppPermissions.Code(AppPermissions.Resources.Certificate, AppPermissions.Actions.View),
                AppPermissions.Code(AppPermissions.Resources.Experience, AppPermissions.Actions.View),
                AppPermissions.Code(AppPermissions.Resources.Research, AppPermissions.Actions.View),
                AppPermissions.Code(AppPermissions.Resources.Audit, AppPermissions.Actions.View)))
            .Distinct().ToList();

        var learnerPerms = Ids(
            AppPermissions.Code(AppPermissions.Resources.Student, AppPermissions.Actions.View),
            AppPermissions.Code(AppPermissions.Resources.Class, AppPermissions.Actions.View),
            AppPermissions.Code(AppPermissions.Resources.Profile, AppPermissions.Actions.View),
            AppPermissions.Code(AppPermissions.Resources.Profile, AppPermissions.Actions.Update),
            AppPermissions.Code(AppPermissions.Resources.Session, AppPermissions.Actions.View))
            .ToList();

        var map = new Dictionary<string, List<Guid>>(StringComparer.OrdinalIgnoreCase)
        {
            ["DIRECTOR"] = directorPerms,
            ["LECTURER"] = lecturerPerms,
            ["LEARNER"] = learnerPerms,
        };

        var updated = 0;
        foreach (var (code, permissionIds) in map)
        {
            var position = await repository.GetByCodeAsync(code);
            if (position is null || permissionIds.Count == 0) continue;

            var existing = await repository.GetPermissionIdsByPositionIdsAsync([position.Id]);
            if ((existing.GetValueOrDefault(position.Id)?.Count ?? 0) > 0) continue;

            var (_, error) = await app.UpdateAsync(position.Id, new UpdatePositionDto(PermissionIds: permissionIds));
            if (error is null) updated++;
            else Console.WriteLine($"[PositionsService] Seed quyền {code} thất bại: {error}");
        }

        if (updated > 0)
            Console.WriteLine($"[PositionsService] Đã seed quyền mặc định cho {updated} chức vụ");
    }
}
