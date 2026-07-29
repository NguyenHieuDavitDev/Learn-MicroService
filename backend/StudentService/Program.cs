using Microsoft.Extensions.Caching.Distributed;
using Shared.Cache;
using Shared.Auth;
using Shared.Config;
using StudentService.Data;
using StudentService.Messaging;
using StudentService.Repositories;
using StudentService.Services;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddAppRedisCache(builder.Configuration, "student");
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.AddStudentDatabase(builder.Configuration);

builder.Services.AddHttpClient<IClassApiClient, ClassApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["CLASS_SERVICE_URL"]
        ?? builder.Configuration["ClassService:BaseUrl"]
        ?? "http://localhost:5003/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<IStudentAppService, StudentAppService>();
builder.Services.AddSingleton<IStudentCacheInvalidator, StudentCacheInvalidator>();
builder.Services.AddStudentMessaging(builder.Configuration);

var app = builder.Build();

await app.InitializeStudentDatabaseAsync();

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (StudentDbContext db, IDistributedCache cache) =>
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

    var payload = new { status = ok ? "healthy" : "unhealthy", service = "StudentService", database = DatabaseBootstrap.DatabaseName, redis = ok };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
