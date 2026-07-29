using Shared.Database;

namespace ResearchWorksService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.ResearchWorks;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddResearchWorksDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<ResearchWorksDbContext>(configuration, Database);

    public static Task InitializeResearchWorksDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<ResearchWorksDbContext>(Database);
}
