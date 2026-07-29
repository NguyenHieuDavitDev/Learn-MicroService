using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Shared.Database;

public static class EfDatabaseExtensions
{
    public static IServiceCollection AddServiceDatabase<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        ServiceDatabase database)
        where TContext : DbContext
    {
        var settings = SqlServerSettings.From(configuration);
        var databaseName = database.ResolveName(configuration);
        var connectionString = settings.BuildConnectionString(databaseName);

        services.AddDbContext<TContext>(options => options.UseSqlServer(connectionString));
        return services;
    }

    public static async Task InitializeServiceDatabaseAsync<TContext>(
        this IHost host,
        ServiceDatabase database,
        CancellationToken cancellationToken = default)
        where TContext : DbContext
    {
        var serviceLabel = database.DefaultName.Replace("Db", "Service");
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();

        for (var attempt = 1; attempt <= 15; attempt++)
        {
            try
            {
                await db.Database.EnsureCreatedAsync(cancellationToken);
                return;
            }
            catch (Exception ex) when (attempt < 15)
            {
                Console.WriteLine($"[{serviceLabel}] Chờ database ({attempt}/15): {ex.Message}");
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }
    }
}
