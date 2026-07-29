using LessonsService.Data;
using LessonsService.Messaging;
using LessonsService.Repositories;
using LessonsService.Services;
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
builder.Services.AddLessonsDatabase(builder.Configuration);

builder.Services.AddHttpClient<IChaptersApiClient, ChaptersApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["CHAPTERS_SERVICE_URL"]
        ?? builder.Configuration["ChaptersService:BaseUrl"]
        ?? "http://localhost:5018/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddScoped<ILessonRepository, LessonRepository>();
builder.Services.AddScoped<ILessonAppService, LessonAppService>();

var app = builder.Build();
await app.InitializeLessonsDatabaseAsync();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (LessonsDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new
    {
        status = ok ? "healthy" : "unhealthy",
        service = "LessonsService",
        database = DatabaseBootstrap.DatabaseName,
    };
    return ok
        ? Results.Ok(payload)
        : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});
app.Run();
