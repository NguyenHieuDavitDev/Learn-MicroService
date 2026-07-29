using Shared.Database;

namespace StudentService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Student;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddStudentDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<StudentDbContext>(configuration, Database);

    public static Task InitializeStudentDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<StudentDbContext>(Database);
}
