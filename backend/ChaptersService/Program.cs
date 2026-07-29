using ChaptersService.Data;
using ChaptersService.Messaging;
using ChaptersService.Repositories;
using ChaptersService.Services;
using Shared.Auth;
using Shared.Config;

Shared.Config.EnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddFrontendCors(builder.Configuration);

builder.Services.AddChaptersDatabase(builder.Configuration);

builder.Services.AddHttpClient<ICoursesApiClient, CoursesApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["COURSES_SERVICE_URL"]
        ?? builder.Configuration["CoursesService:BaseUrl"]
        ?? "http://localhost:5017/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddScoped<IChapterRepository, ChapterRepository>();
builder.Services.AddScoped<IChapterAppService, ChapterAppService>();

var app = builder.Build();

await app.InitializeChaptersDatabaseAsync();

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (ChaptersDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new { status = ok ? "healthy" : "unhealthy", service = "ChaptersService", database = DatabaseBootstrap.DatabaseName };
    return ok ? Results.Ok(payload) : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
