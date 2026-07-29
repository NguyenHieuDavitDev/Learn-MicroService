using ContractsService.Data;
using ContractsService.Messaging;
using ContractsService.Repositories;
using ContractsService.Services;
using Shared.Auth;
using Shared.Config;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.AddContractsDatabase(builder.Configuration);

builder.Services.AddHttpClient<ITypesApiClient, TypesApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["TYPES_SERVICE_URL"]
        ?? builder.Configuration["TypesService:BaseUrl"]
        ?? "http://localhost:5011/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddHttpClient<IUsersApiClient, UsersApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["USERS_SERVICE_URL"]
        ?? builder.Configuration["UsersService:BaseUrl"]
        ?? "http://localhost:5005/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddScoped<IContractRepository, ContractRepository>();
builder.Services.AddScoped<IContractAppService, ContractAppService>();

var app = builder.Build();

await app.InitializeContractsDatabaseAsync();

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (ContractsDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new { status = ok ? "healthy" : "unhealthy", service = "ContractsService", database = DatabaseBootstrap.DatabaseName };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
