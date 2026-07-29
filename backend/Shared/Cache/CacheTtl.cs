namespace Shared.Cache;

public static class CacheTtl
{
    public static readonly TimeSpan List = TimeSpan.FromMinutes(3);
    public static readonly TimeSpan Detail = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan ExternalApi = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan AuditLog = TimeSpan.FromSeconds(30);
}
