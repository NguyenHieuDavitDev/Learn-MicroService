using Shared.Database;

namespace CoursesService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Courses;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddCoursesDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<CoursesDbContext>(configuration, Database);

    public static Task InitializeCoursesDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<CoursesDbContext>(Database);
}
