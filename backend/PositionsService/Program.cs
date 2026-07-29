using PositionsService.Data;
using PositionsService.Messaging;
using PositionsService.Repositories;
using PositionsService.Services;
using Shared.Auth;
using Shared.Config;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.AddPositionsDatabase(builder.Configuration);
builder.Services.AddScoped<IPositionRepository, PositionRepository>();
builder.Services.AddScoped<IPositionAppService, PositionAppService>();

builder.Services.AddHttpClient<IPermissionsApiClient, PermissionsApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["PERMISSIONS_SERVICE_URL"]
        ?? builder.Configuration["PermissionsService:BaseUrl"]
        ?? "http://localhost:5008/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

var app = builder.Build();

await app.InitializePositionsDatabaseAsync();
await PositionSeedService.SeedDefaultPositionsAsync(app.Services);

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (PositionsDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new { status = ok ? "healthy" : "unhealthy", service = "PositionsService", database = DatabaseBootstrap.DatabaseName };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
