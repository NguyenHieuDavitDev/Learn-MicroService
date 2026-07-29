using Microsoft.EntityFrameworkCore;
using Shared.Database;

namespace PositionsService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Positions;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddPositionsDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<PositionsDbContext>(configuration, Database);

    public static async Task InitializePositionsDatabaseAsync(this IHost host)
    {
        await host.InitializeServiceDatabaseAsync<PositionsDbContext>(Database);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PositionsDbContext>();
        await ApplySchemaUpdatesAsync(db);
    }

    private static async Task ApplySchemaUpdatesAsync(PositionsDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.Positions', 'DefaultRoleName') IS NULL
                ALTER TABLE [dbo].[Positions] ADD [DefaultRoleName] VARCHAR(50) NULL;
            """);

        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.PositionPermissions', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[PositionPermissions] (
                    [PositionId] UNIQUEIDENTIFIER NOT NULL,
                    [PermissionId] UNIQUEIDENTIFIER NOT NULL,
                    [AssignedAt] DATETIME2(7) NOT NULL,
                    CONSTRAINT [PK_PositionPermissions] PRIMARY KEY ([PositionId], [PermissionId]),
                    CONSTRAINT [FK_PositionPermissions_Positions_PositionId]
                        FOREIGN KEY ([PositionId]) REFERENCES [dbo].[Positions] ([Id]) ON DELETE CASCADE
                );
                CREATE INDEX [IX_PositionPermissions_PermissionId]
                    ON [dbo].[PositionPermissions] ([PermissionId]);
            END
            """);
    }
}
