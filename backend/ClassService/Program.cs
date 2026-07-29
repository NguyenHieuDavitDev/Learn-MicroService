using Microsoft.Extensions.Caching.Distributed;
using Shared.Cache;
using Shared.Auth;
using Shared.Config;
using ClassService.Data;
using ClassService.Messaging;
using ClassService.Repositories;
using ClassService.Services;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddAppRedisCache(builder.Configuration, "class");
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.AddClassDatabase(builder.Configuration);

builder.Services.AddHttpClient<IStudentApiClient, StudentApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["STUDENT_SERVICE_URL"]
        ?? builder.Configuration["StudentService:BaseUrl"]
        ?? "http://localhost:5001/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddScoped<IClassRepository, ClassRepository>();
builder.Services.AddScoped<IClassAppService, ClassAppService>();
builder.Services.AddSingleton<IClassCacheInvalidator, ClassCacheInvalidator>();
builder.Services.AddClassMessaging(builder.Configuration);

var app = builder.Build();

await app.InitializeClassDatabaseAsync();

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (ClassDbContext db, IDistributedCache cache) =>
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

    var payload = new { status = ok ? "healthy" : "unhealthy", service = "ClassService", database = DatabaseBootstrap.DatabaseName, redis = ok };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
