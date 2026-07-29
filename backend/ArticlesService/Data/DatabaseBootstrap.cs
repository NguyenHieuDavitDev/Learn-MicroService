using Shared.Database;

namespace ArticlesService.Data;

public static class DatabaseBootstrap
{
    public static ServiceDatabase Database => ServiceDatabase.Articles;
    public static string DatabaseName => Database.DefaultName;

    public static IServiceCollection AddArticlesDatabase(
        this IServiceCollection services, IConfiguration configuration) =>
        services.AddServiceDatabase<ArticlesDbContext>(configuration, Database);

    public static Task InitializeArticlesDatabaseAsync(this IHost host) =>
        host.InitializeServiceDatabaseAsync<ArticlesDbContext>(Database);
}
