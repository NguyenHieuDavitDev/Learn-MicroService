using UsersService.Data;
using UsersService.Messaging;
using UsersService.Repositories;
using UsersService.Services;
using Shared.Auth;
using Shared.Config;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.AddUsersDatabase(builder.Configuration);

builder.Services.AddHttpClient<IRolesApiClient, RolesApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ROLES_SERVICE_URL"]
        ?? builder.Configuration["RolesService:BaseUrl"]
        ?? "http://localhost:5006/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddHttpClient<IStudentApiClient, StudentApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["STUDENT_SERVICE_URL"]
        ?? builder.Configuration["StudentService:BaseUrl"]
        ?? "http://localhost:5001/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddHttpClient<IProfilesApiClient, ProfilesApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["USERPROFILES_SERVICE_URL"]
        ?? builder.Configuration["UserProfilesService:BaseUrl"]
        ?? "http://localhost:5007/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddHttpClient<IPositionsApiClient, PositionsApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["POSITIONS_SERVICE_URL"]
        ?? builder.Configuration["PositionsService:BaseUrl"]
        ?? "http://localhost:5009/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserAppService, UserAppService>();

var app = builder.Build();

await app.InitializeUsersDatabaseAsync();

// Chờ RolesService (+ Profiles + Positions) rồi seed users
for (var attempt = 1; attempt <= 15; attempt++)
{
  try
  {
    await UserSeedService.SeedDefaultUsersAsync(app.Services);
    break;
  }
  catch (Exception ex)
  {
    if (attempt < 15)
    {
      Console.WriteLine($"[UsersService] Chờ Roles/Profiles/Positions ({attempt}/15): {ex.Message}");
      await Task.Delay(TimeSpan.FromSeconds(2));
    }
    else
      Console.WriteLine($"[UsersService] Không seed được tài khoản mẫu: {ex.Message}");
  }
}

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (UsersDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new { status = ok ? "healthy" : "unhealthy", service = "UsersService", database = DatabaseBootstrap.DatabaseName };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
