using Shared.Database;

namespace NotificationService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Notification;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddNotificationDatabase(this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<NotificationDbContext>(configuration, Database);

    public static Task InitializeNotificationDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<NotificationDbContext>(Database);
}
