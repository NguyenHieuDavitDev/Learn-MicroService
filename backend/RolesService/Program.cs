using RolesService.Data;
using RolesService.Messaging;
using RolesService.Repositories;
using RolesService.Services;
using Shared.Auth;
using Shared.Config;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.AddRolesDatabase(builder.Configuration);

builder.Services.AddHttpClient<IPermissionsApiClient, PermissionsApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["PERMISSIONS_SERVICE_URL"]
        ?? builder.Configuration["PermissionsService:BaseUrl"]
        ?? "http://localhost:5008/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IRoleAppService, RoleAppService>();

var app = builder.Build();

await app.InitializeRolesDatabaseAsync();
await RoleSeedService.SeedDefaultRolesAsync(app.Services);

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (RolesDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new { status = ok ? "healthy" : "unhealthy", service = "RolesService", database = DatabaseBootstrap.DatabaseName };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
