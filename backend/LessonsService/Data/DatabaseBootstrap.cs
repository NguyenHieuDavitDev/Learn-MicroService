using Shared.Database;

namespace LessonsService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Lessons;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddLessonsDatabase(
        this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<LessonsDbContext>(configuration, Database);

    public static Task InitializeLessonsDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<LessonsDbContext>(Database);
}
