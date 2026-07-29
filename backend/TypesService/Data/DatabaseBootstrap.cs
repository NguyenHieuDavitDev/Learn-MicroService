using Shared.Database;

namespace TypesService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Types;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddTypesDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<TypesDbContext>(configuration, Database);

    public static Task InitializeTypesDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<TypesDbContext>(Database);
}
