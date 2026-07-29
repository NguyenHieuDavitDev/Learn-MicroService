using Shared.Database;

namespace QaService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Qa;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddQaDatabase(
        this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<QaDbContext>(configuration, Database);

    public static Task InitializeQaDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<QaDbContext>(Database);
}
