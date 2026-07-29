using Shared.Database;
using Microsoft.EntityFrameworkCore;

namespace ContractsService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Contracts;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddContractsDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<ContractsDbContext>(configuration, Database);

    public static async Task InitializeContractsDatabaseAsync(this IHost host)
    {
        await host.InitializeServiceDatabaseAsync<ContractsDbContext>(Database);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ContractsDbContext>();
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.Contracts', 'UserId') IS NULL
                ALTER TABLE dbo.Contracts ADD UserId uniqueidentifier NULL;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Contracts_UserId' AND object_id = OBJECT_ID(N'dbo.Contracts'))
                CREATE INDEX IX_Contracts_UserId ON dbo.Contracts(UserId);
            """);
    }
}
