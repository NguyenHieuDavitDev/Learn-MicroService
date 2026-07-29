using Shared.Config;
using Shared.Database;
using Microsoft.Data.SqlClient;

Shared.Config.EnvLoader.Load();

var listOnly = args.Contains("--list", StringComparer.OrdinalIgnoreCase);

var settings = SqlServerSettings.From();
var connectionString = Environment.GetEnvironmentVariable("DB_INIT_CONNECTION")
    ?? settings.MasterConnectionString;

Console.WriteLine(">> Đang chờ SQL Server sẵn sàng...");
await using var connection = await OpenWithRetryAsync(connectionString);

if (listOnly)
{
    await ListDatabasesAsync(connection, settings);
    return 0;
}

var repoRoot = FindRepoRoot();
var sqlFile = Path.Combine(repoRoot, "docker", "sql", "init-databases.sql");

if (!File.Exists(sqlFile))
{
    Console.Error.WriteLine($"Không tìm thấy file SQL: {sqlFile}");
    return 1;
}

var script = await File.ReadAllTextAsync(sqlFile);
var batches = SplitBatches(script).Where(b => !string.IsNullOrWhiteSpace(b)).ToList();

Console.WriteLine(">> Tạo database cho từng service (StudentDb, ClassDb, NotificationDb, UsersDb, RolesDb, AuthDb, UserProfilesDb, PermissionsDb, PositionsDb, DepartmentsDb, TypesDb, ContractsDb, InsuranceDb, CertificatesDb, ExperiencesDb, ResearchWorksDb, CoursesDb, ChaptersDb, LessonsDb, ArticlesDb, QaDb)...");
foreach (var batch in batches)
{
    await using var cmd = new SqlCommand(batch, connection) { CommandTimeout = 120 };
    await cmd.ExecuteNonQueryAsync();
}

Console.WriteLine(">> DbInit hoàn tất");
await ListDatabasesAsync(connection, settings);
return 0;

static async Task ListDatabasesAsync(SqlConnection connection, SqlServerSettings settings)
{
    const string sql = """
        SELECT name
        FROM sys.databases
        WHERE database_id > 4
        ORDER BY name;
        """;

    await using var cmd = new SqlCommand(sql, connection);
    await using var reader = await cmd.ExecuteReaderAsync();

    Console.WriteLine();
    Console.WriteLine($"SQL Server: {settings.Server}  |  User: {settings.User}");
    Console.WriteLine("Database của project (user DB trên instance này):");

    var found = false;
    while (await reader.ReadAsync())
    {
        found = true;
        Console.WriteLine($"  - {reader.GetString(0)}");
    }

    if (!found)
        Console.WriteLine("  (chưa có database user nào)");
}

static string FindRepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "docker-compose.yml")))
            return dir.FullName;
        dir = dir.Parent;
    }

    throw new InvalidOperationException("Không tìm thấy thư mục gốc project (docker-compose.yml).");
}

static IEnumerable<string> SplitBatches(string script)
{
    var normalized = script.Replace("\r\n", "\n");
    var batch = new List<string>();

    foreach (var line in normalized.Split('\n'))
    {
        if (line.Trim().Equals("GO", StringComparison.OrdinalIgnoreCase))
        {
            if (batch.Count > 0)
            {
                yield return string.Join('\n', batch);
                batch.Clear();
            }
            continue;
        }

        batch.Add(line);
    }

    if (batch.Count > 0)
        yield return string.Join('\n', batch);
}

static async Task<SqlConnection> OpenWithRetryAsync(string connectionString)
{
    const int maxAttempts = 45;

    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            return connection;
        }
        catch (SqlException ex) when (attempt < maxAttempts)
        {
            Console.WriteLine($"   SQL chưa sẵn sàng (lần {attempt}/{maxAttempts}): {ex.Message}");
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }

    throw new InvalidOperationException("Không kết nối được SQL Server sau nhiều lần thử.");
}
