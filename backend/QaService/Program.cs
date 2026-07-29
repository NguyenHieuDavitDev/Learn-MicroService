using QaService.Data;
using QaService.Messaging;
using QaService.Repositories;
using QaService.Services;
using Shared.Auth;
using Shared.Config;

EnvLoader.Load();
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy =
        System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);
builder.Services.AddQaDatabase(builder.Configuration);

builder.Services.AddHttpClient<IUsersApiClient, UsersApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["USERS_SERVICE_URL"]
        ?? builder.Configuration["UsersService:BaseUrl"]
        ?? "http://localhost:5005/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddScoped<IQaRepository, QaRepository>();
builder.Services.AddScoped<IQaAppService, QaAppService>();

var app = builder.Build();
await app.InitializeQaDatabaseAsync();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (QaDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new
    {
        status = ok ? "healthy" : "unhealthy",
        service = "QaService",
        database = DatabaseBootstrap.DatabaseName,
    };
    return ok
        ? Results.Ok(payload)
        : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});
app.Run();
