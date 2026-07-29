using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared.Database;

namespace UserProfilesService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.UserProfiles;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddUserProfilesDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<UserProfilesDbContext>(configuration, Database);

    public static async Task InitializeUserProfilesDatabaseAsync(this IHost host)
    {
        await host.InitializeServiceDatabaseAsync<UserProfilesDbContext>(Database);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UserProfilesDbContext>();
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH('dbo.UserProfiles', 'CvLayoutJson') IS NULL
                ALTER TABLE dbo.UserProfiles ADD CvLayoutJson nvarchar(500) NULL;
            IF COL_LENGTH('dbo.UserProfiles', 'CvContentJson') IS NULL
                ALTER TABLE dbo.UserProfiles ADD CvContentJson nvarchar(4000) NULL;
            """);
    }
}
