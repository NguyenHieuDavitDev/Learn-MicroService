using Shared.Database;

namespace CertificatesService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Certificates;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddCertificatesDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<CertificatesDbContext>(configuration, Database);

    public static Task InitializeCertificatesDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<CertificatesDbContext>(Database);
}
