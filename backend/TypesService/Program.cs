using Shared.Auth;
using Shared.Config;
using TypesService.Data;
using TypesService.Repositories;
using TypesService.Services;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.AddTypesDatabase(builder.Configuration);
builder.Services.AddScoped<ITypeRepository, TypeRepository>();
builder.Services.AddScoped<ITypeAppService, TypeAppService>();

var app = builder.Build();

await app.InitializeTypesDatabaseAsync();
await TypeSeedService.SeedDefaultTypesAsync(app.Services);

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (TypesDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new { status = ok ? "healthy" : "unhealthy", service = "TypesService", database = DatabaseBootstrap.DatabaseName };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
