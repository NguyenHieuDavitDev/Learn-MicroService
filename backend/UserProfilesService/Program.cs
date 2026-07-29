using UserProfilesService.Data;
using UserProfilesService.Messaging;
using UserProfilesService.Repositories;
using UserProfilesService.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.FileProviders;
using Shared.Auth;
using Shared.Config;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = AvatarStorageService.MaxBytes + 64 * 1024;
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = AvatarStorageService.MaxBytes + 64 * 1024;
});

builder.Services.AddUserProfilesDatabase(builder.Configuration);

builder.Services.AddHttpClient<IUsersApiClient, UsersApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["USERS_SERVICE_URL"]
        ?? builder.Configuration["UsersService:BaseUrl"]
        ?? "http://localhost:5005/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddSingleton<IAvatarStorageService, AvatarStorageService>();
builder.Services.AddScoped<IUserProfileRepository, UserProfileRepository>();
builder.Services.AddScoped<IUserProfileAppService, UserProfileAppService>();

var app = builder.Build();

await app.InitializeUserProfilesDatabaseAsync();

var avatarStorage = app.Services.GetRequiredService<IAvatarStorageService>();
Directory.CreateDirectory(avatarStorage.AvatarsDirectory);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(avatarStorage.AvatarsDirectory),
    RequestPath = "/uploads/avatars",
});

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (UserProfilesDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new { status = ok ? "healthy" : "unhealthy", service = "UserProfilesService", database = DatabaseBootstrap.DatabaseName };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
