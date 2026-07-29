using Microsoft.Extensions.Configuration;
using Shared.Database;

namespace Shared;

public static class SqlConnectionBuilder
{
    public static string Build(
        string databaseName,
        string? server = null,
        string? user = null,
        string? password = null)
    {
        if (server is null && user is null && password is null)
            return SqlServerSettings.From().BuildConnectionString(databaseName);

        var settings = new SqlServerSettings
        {
            Server = server ?? Environment.GetEnvironmentVariable("SQL_SERVER") ?? "localhost,14333",
            User = user ?? Environment.GetEnvironmentVariable("SQL_USER") ?? "sa",
            Password = password ?? Environment.GetEnvironmentVariable("SQL_PASSWORD") ?? "123456Aa@",
        };
        return settings.BuildConnectionString(databaseName);
    }

    public static string Build(IConfiguration configuration, ServiceDatabase database)
    {
        var settings = SqlServerSettings.From(configuration);
        return settings.BuildConnectionString(database.ResolveName(configuration));
    }

    public static string BuildMaster(string? server = null, string? user = null, string? password = null) =>
        Build("master", server, user, password);
}
