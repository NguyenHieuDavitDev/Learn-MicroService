using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Config;

public static class CorsExtensions
{
    public static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origin = configuration["FRONTEND_URL"]
            ?? Environment.GetEnvironmentVariable("FRONTEND_URL")
            ?? "http://localhost:5173";

        services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
            p.WithOrigins(origin.TrimEnd('/')).AllowAnyHeader().AllowAnyMethod()));

        return services;
    }
}
