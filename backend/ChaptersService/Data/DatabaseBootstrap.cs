using Shared.Database;

namespace ChaptersService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Chapters;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddChaptersDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<ChaptersDbContext>(configuration, Database);

    public static Task InitializeChaptersDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<ChaptersDbContext>(Database);
}
