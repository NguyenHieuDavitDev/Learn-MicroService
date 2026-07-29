using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Cache;

public static class RedisCacheExtensions
{
    public static IServiceCollection AddAppRedisCache(
        this IServiceCollection services,
        IConfiguration configuration,
        string instancePrefix)
    {
        var connection = configuration["REDIS_CONNECTION"]
            ?? configuration["Redis:Connection"]
            ?? "localhost:6379";

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = connection;
            options.InstanceName = $"{instancePrefix}:";
        });

        return services;
    }
}
