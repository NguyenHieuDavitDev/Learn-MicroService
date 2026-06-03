using MassTransit;
using Microsoft.EntityFrameworkCore;
using ClassService.Data;
using ClassService.Interfaces;
using ClassService.Messaging;
using ClassService.Repositories;
using ClassService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);
builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddDbContext<ClassDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHttpClient<IStudentApiClient, StudentApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["StudentService:BaseUrl"] ?? "http://localhost:5001/");
});

builder.Services.AddScoped<IClassRepository, ClassRepository>();
builder.Services.AddScoped<IClassAppService, ClassAppService>();
builder.Services.AddClassMessaging(builder.Configuration);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<ClassDbContext>().Database.EnsureCreated();

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors("AllowFrontend");
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "ClassService" }));

app.Run();
