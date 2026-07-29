using Shared.Database;

namespace DepartmentsService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Departments;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddDepartmentsDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<DepartmentsDbContext>(configuration, Database);

    public static Task InitializeDepartmentsDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<DepartmentsDbContext>(Database);
}
