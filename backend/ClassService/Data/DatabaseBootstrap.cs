using Shared.Database;

namespace ClassService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Class;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddClassDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<ClassDbContext>(configuration, Database);

    public static Task InitializeClassDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<ClassDbContext>(Database);
}
