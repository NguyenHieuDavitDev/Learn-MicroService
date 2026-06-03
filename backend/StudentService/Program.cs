using Microsoft.EntityFrameworkCore;
using StudentService.Data;
using StudentService.Interfaces;
using StudentService.Messaging;
using StudentService.Repositories;
using StudentService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddMemoryCache();
builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddDbContext<StudentDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHttpClient<IClassApiClient, ClassApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ClassService:BaseUrl"] ?? "http://localhost:5003/");
});

builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<IStudentAppService, StudentAppService>();
builder.Services.AddStudentMessaging(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StudentDbContext>();
    await db.Database.EnsureCreatedAsync();
    await db.Database.ExecuteSqlRawAsync("""
        IF COL_LENGTH('Students', 'ClassRoomId') IS NULL
            ALTER TABLE Students ADD ClassRoomId INT NULL;
        IF COL_LENGTH('Students', 'ClassCode') IS NULL
            ALTER TABLE Students ADD ClassCode NVARCHAR(50) NULL;
        IF COL_LENGTH('Students', 'ClassName') IS NULL
            ALTER TABLE Students ADD ClassName NVARCHAR(100) NULL;
        """);
}

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "StudentService" }));

app.Run();
