using AuthService.Data;
using AuthService.Messaging;
using AuthService.Repositories;
using AuthService.Services;
using Shared.Auth;
using Shared.Config;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.AddAuthDatabase(builder.Configuration);

builder.Services.AddHttpClient<IUsersApiClient, UsersApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["USERS_SERVICE_URL"]
        ?? builder.Configuration["UsersService:BaseUrl"]
        ?? "http://localhost:5005/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddScoped<IAuthTokenRepository, AuthTokenRepository>();
builder.Services.AddScoped<IAuthAppService, AuthAppService>();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();

var app = builder.Build();

await app.InitializeAuthDatabaseAsync();

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (AuthDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new { status = ok ? "healthy" : "unhealthy", service = "AuthService", database = DatabaseBootstrap.DatabaseName };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
