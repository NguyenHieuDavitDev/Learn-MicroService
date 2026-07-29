using ArticlesService.Data;
using ArticlesService.Messaging;
using ArticlesService.Repositories;
using ArticlesService.Services;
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
builder.Services.AddArticlesDatabase(builder.Configuration);

builder.Services.AddHttpClient<IUsersApiClient, UsersApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["USERS_SERVICE_URL"]
        ?? builder.Configuration["UsersService:BaseUrl"]
        ?? "http://localhost:5005/");
}).AddHttpMessageHandler<InternalServiceKeyHandler>();

builder.Services.AddScoped<IArticleRepository, ArticleRepository>();
builder.Services.AddScoped<IArticleAppService, ArticleAppService>();

var app = builder.Build();
await app.InitializeArticlesDatabaseAsync();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (ArticlesDbContext db) =>
{
    var ok = await db.Database.CanConnectAsync();
    var payload = new
    {
        status = ok ? "healthy" : "unhealthy",
        service = "ArticlesService",
        database = DatabaseBootstrap.DatabaseName,
    };
    return ok
        ? Results.Ok(payload)
        : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});
app.Run();
