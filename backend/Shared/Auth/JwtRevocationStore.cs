using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Shared.Auth;

public interface IJwtRevocationStore
{
    Task RevokeAsync(string jti, TimeSpan ttl, CancellationToken ct = default);
    Task<bool> IsRevokedAsync(string jti, CancellationToken ct = default);
}

/// <summary>
/// Lưu jti đã thu hồi trên Redis (key chung giữa các microservice).
/// </summary>
public sealed class RedisJwtRevocationStore : IJwtRevocationStore
{
    private readonly Lazy<IConnectionMultiplexer?> _mux;

    public RedisJwtRevocationStore(IConfiguration configuration)
    {
        var connection = configuration["REDIS_CONNECTION"]
            ?? configuration["Redis:Connection"]
            ?? "localhost:6379";

        _mux = new Lazy<IConnectionMultiplexer?>(() =>
        {
            try { return ConnectionMultiplexer.Connect(connection); }
            catch { return null; }
        });
    }

    private static string Key(string jti) => $"jwt:revoked:{jti}";

    public async Task RevokeAsync(string jti, TimeSpan ttl, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(jti)) return;
        var mux = _mux.Value;
        if (mux is null) return;
        if (ttl <= TimeSpan.Zero) ttl = TimeSpan.FromMinutes(1);

        var db = mux.GetDatabase();
        await db.StringSetAsync(Key(jti), "1", ttl);
    }

    public async Task<bool> IsRevokedAsync(string jti, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(jti)) return false;
        var mux = _mux.Value;
        if (mux is null) return false;

        var db = mux.GetDatabase();
        return await db.KeyExistsAsync(Key(jti));
    }
}

public static class JwtRevocationServiceCollectionExtensions
{
    public static IServiceCollection AddJwtRevocationStore(this IServiceCollection services)
    {
        services.AddSingleton<IJwtRevocationStore, RedisJwtRevocationStore>();
        return services;
    }
}
