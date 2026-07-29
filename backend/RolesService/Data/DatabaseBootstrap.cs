using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared.Database;

namespace RolesService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Roles;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddRolesDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<RolesDbContext>(configuration, Database);

    public static async Task InitializeRolesDatabaseAsync(this IHost host)
    {
        await host.InitializeServiceDatabaseAsync<RolesDbContext>(Database);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RolesDbContext>();
        await ApplySchemaUpdatesAsync(db);
    }

    /// <summary>
    /// EnsureCreated không thêm bảng mới khi DB đã tồn tại — tạo RolePermissions nếu thiếu.
    /// </summary>
    private static async Task ApplySchemaUpdatesAsync(RolesDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.RolePermissions', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[RolePermissions] (
                    [RoleId] INT NOT NULL,
                    [PermissionId] UNIQUEIDENTIFIER NOT NULL,
                    [AssignedAt] DATETIME2(7) NOT NULL,
                    CONSTRAINT [PK_RolePermissions] PRIMARY KEY ([RoleId], [PermissionId]),
                    CONSTRAINT [FK_RolePermissions_Roles_RoleId]
                        FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Roles] ([Id]) ON DELETE CASCADE
                );
                CREATE INDEX [IX_RolePermissions_PermissionId]
                    ON [dbo].[RolePermissions] ([PermissionId]);
            END
            """);
    }
}
