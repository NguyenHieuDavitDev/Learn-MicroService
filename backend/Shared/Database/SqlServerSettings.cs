using Microsoft.Extensions.Configuration;

namespace Shared.Database;

public sealed class SqlServerSettings
{
    public required string Server { get; init; }
    public required string User { get; init; }
    public required string Password { get; init; }

    public string BuildConnectionString(string database) =>
        $"Server={Server};Database={database};User Id={User};Password={Password};TrustServerCertificate=True;";

    public string MasterConnectionString => BuildConnectionString("master");

    public static SqlServerSettings From(IConfiguration? configuration = null)
    {
        static string Get(IConfiguration? config, string key, string fallback) =>
            config?[key]
            ?? Environment.GetEnvironmentVariable(key)
            ?? fallback;

        return new SqlServerSettings
        {
            Server = Get(configuration, "SQL_SERVER", "localhost,14333"),
            User = Get(configuration, "SQL_USER", "sa"),
            Password = Get(configuration, "SQL_PASSWORD", "123456Aa@"),
        };
    }
}
