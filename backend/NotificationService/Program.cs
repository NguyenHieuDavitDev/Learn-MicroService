using Microsoft.Extensions.Caching.Distributed;
using NotificationService.Data;
using NotificationService.Messaging;
using NotificationService.Repositories;
using NotificationService.Services;
using Shared.Cache;
using Shared.Auth;
using Shared.Config;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddAppRedisCache(builder.Configuration, "notification");
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.AddNotificationDatabase(builder.Configuration);
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IAuditLogQueryService, AuditLogQueryService>();
builder.Services.AddScoped<IAuditLogWriter, AuditLogWriter>();
builder.Services.AddSingleton<IAuditCacheInvalidator, AuditCacheInvalidator>();
builder.Services.AddNotificationMessaging(builder.Configuration);

var app = builder.Build();

await app.InitializeNotificationDatabaseAsync();

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (NotificationDbContext db, IDistributedCache cache) =>
{
    var ok = await db.Database.CanConnectAsync();
    try
    {
        await cache.SetStringAsync("health:ping", "1", new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(5),
        });
    }
    catch
    {
        ok = false;
    }

    var payload = new { status = ok ? "healthy" : "unhealthy", service = "NotificationService", database = DatabaseBootstrap.DatabaseName, redis = ok };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
