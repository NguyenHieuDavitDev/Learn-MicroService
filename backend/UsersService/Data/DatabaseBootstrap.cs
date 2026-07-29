using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared.Database;

namespace UsersService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Users;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddUsersDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<UsersDbContext>(configuration, Database);

    public static async Task InitializeUsersDatabaseAsync(this IHost host)
    {
        await host.InitializeServiceDatabaseAsync<UsersDbContext>(Database);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        await ApplySchemaUpdatesAsync(db);
    }

    /// <summary>
    /// EnsureCreated không cập nhật bảng cũ — tái tạo Users khi schema Id đổi int → UUID.
    /// </summary>
    private static async Task ApplySchemaUpdatesAsync(UsersDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL
               AND EXISTS (
                 SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                 WHERE TABLE_SCHEMA = N'dbo' AND TABLE_NAME = N'Users'
                   AND COLUMN_NAME = N'Id' AND DATA_TYPE = N'int'
               )
            BEGIN
                DROP TABLE [dbo].[Users];
            END
            """);

        // Nếu đã drop bảng cũ, tạo lại theo model hiện tại
        await db.Database.EnsureCreatedAsync();

        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL
               AND COL_LENGTH('dbo.Users', 'Status') IS NULL
            BEGIN
                ALTER TABLE [Users] ADD [Status] TINYINT NOT NULL CONSTRAINT DF_Users_Status DEFAULT 1;
                ALTER TABLE [Users] ADD [IsLocked] BIT NOT NULL CONSTRAINT DF_Users_IsLocked DEFAULT 0;
                ALTER TABLE [Users] ADD [FailedLoginCount] INT NOT NULL CONSTRAINT DF_Users_FailedLoginCount DEFAULT 0;
                ALTER TABLE [Users] ADD [PasswordVersion] NVARCHAR(255) NOT NULL CONSTRAINT DF_Users_PasswordVersion DEFAULT N'';
                ALTER TABLE [Users] ADD [LastLoginAt] DATETIME2(7) NULL;
                ALTER TABLE [Users] ADD [LastPasswordChangedAt] DATETIME2(7) NULL;
                ALTER TABLE [Users] ADD [UpdatedAt] DATETIME2(7) NULL;
                ALTER TABLE [Users] ADD [IsDeleted] BIT NOT NULL CONSTRAINT DF_Users_IsDeleted DEFAULT 0;
            END
            """);

        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.Users', 'StudentId') IS NULL
                ALTER TABLE [Users] ADD [StudentId] INT NULL;
            """);

        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL
               AND NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE name = N'IX_Users_StudentId' AND object_id = OBJECT_ID(N'dbo.Users')
            )
            CREATE UNIQUE NONCLUSTERED INDEX [IX_Users_StudentId]
                ON [Users]([StudentId])
                WHERE [StudentId] IS NOT NULL;
            """);

        // Migrate IsActive → Status nếu còn cột cũ
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.Users', 'IsActive') IS NOT NULL
               AND COL_LENGTH('dbo.Users', 'Status') IS NOT NULL
            BEGIN
                EXEC(N'UPDATE [Users] SET [Status] = CASE WHEN [IsActive] = 1 THEN 1 ELSE 0 END');
                ALTER TABLE [Users] DROP COLUMN [IsActive];
            END
            """);

        // UserProfiles đã tách sang UserProfilesService / UserProfilesDb
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.UserProfiles', N'U') IS NOT NULL
                DROP TABLE [dbo].[UserProfiles];
            """);

        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.UserPositions', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[UserPositions] (
                    [UserId] UNIQUEIDENTIFIER NOT NULL,
                    [PositionId] UNIQUEIDENTIFIER NOT NULL,
                    [AssignedAt] DATETIME2(7) NOT NULL,
                    CONSTRAINT [PK_UserPositions] PRIMARY KEY ([UserId], [PositionId]),
                    CONSTRAINT [FK_UserPositions_Users_UserId]
                        FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id]) ON DELETE CASCADE
                );
                CREATE INDEX [IX_UserPositions_PositionId]
                    ON [dbo].[UserPositions] ([PositionId]);
            END
            """);
    }
}
