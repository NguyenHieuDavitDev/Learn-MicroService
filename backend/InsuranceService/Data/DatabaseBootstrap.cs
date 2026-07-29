using Shared.Database;

namespace InsuranceService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Insurance;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddInsuranceDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<InsuranceDbContext>(configuration, Database);

    public static Task InitializeInsuranceDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<InsuranceDbContext>(Database);
}
