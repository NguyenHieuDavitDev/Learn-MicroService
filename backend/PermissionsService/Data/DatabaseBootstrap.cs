using Shared.Database;

namespace PermissionsService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Permissions;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddPermissionsDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<PermissionsDbContext>(configuration, Database);

    public static Task InitializePermissionsDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<PermissionsDbContext>(Database);
}
