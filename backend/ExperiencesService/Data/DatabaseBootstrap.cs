using Shared.Database;

namespace ExperiencesService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Experiences;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddExperiencesDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<ExperiencesDbContext>(configuration, Database);

    public static Task InitializeExperiencesDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<ExperiencesDbContext>(Database);
}
