using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared.Database;

namespace AuthService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Auth;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddAuthDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<AuthDbContext>(configuration, Database);

    public static async Task InitializeAuthDatabaseAsync(this IHost host)
    {
        // Bảng lỗi từ lần tạo trước (RefreshToken varchar(max) + index) → drop để EnsureCreated tạo lại
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
            try
            {
                await db.Database.ExecuteSqlRawAsync("""
                    IF OBJECT_ID(N'dbo.AuthTokens', N'U') IS NOT NULL
                       AND EXISTS (
                         SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                         WHERE TABLE_SCHEMA = N'dbo' AND TABLE_NAME = N'AuthTokens'
                           AND COLUMN_NAME = N'RefreshToken'
                           AND (DATA_TYPE = N'varchar' OR DATA_TYPE = N'nvarchar')
                           AND (CHARACTER_MAXIMUM_LENGTH = -1 OR CHARACTER_MAXIMUM_LENGTH IS NULL OR CHARACTER_MAXIMUM_LENGTH > 255)
                       )
                    DROP TABLE [dbo].[AuthTokens];
                    """);
            }
            catch
            {
                // DB chưa sẵn sàng — EnsureCreated sẽ retry
            }
        }

        await host.InitializeServiceDatabaseAsync<AuthDbContext>(Database);
    }
}
