using PermissionsService.Dto;
using PermissionsService.Repositories;
using Shared.Auth;

namespace PermissionsService.Services;

public static class PermissionSeedService
{
    public static async Task SeedDefaultPermissionsAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPermissionRepository>();
        var appService = scope.ServiceProvider.GetRequiredService<IPermissionAppService>();

        var created = 0;
        foreach (var (code, description) in AppPermissions.DefaultCatalog())
        {
            if (await repository.CodeExistsAsync(code))
                continue;

            var (result, error) = await appService.CreateAsync(new CreatePermissionDto(code, description));
            if (result is not null) created++;
            else Console.WriteLine($"[PermissionsService] Seed {code} thất bại: {error}");
        }

        if (created > 0)
            Console.WriteLine($"[PermissionsService] Đã seed {created} permission (VIEW/CREATE/UPDATE/DELETE)");
    }
}
