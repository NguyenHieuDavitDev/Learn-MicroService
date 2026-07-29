using System.Net.Http.Json;
using System.Text.Json;
using MassTransit;
using Microsoft.Extensions.Caching.Distributed;
using Shared.Cache;
using Shared.Events;
using ClassService.Repositories;

namespace ClassService.Messaging;

public interface IClassCacheInvalidator
{
    Task InvalidateAsync(int? classId = null);
}

public class ClassCacheInvalidator : IClassCacheInvalidator
{
    private readonly IDistributedCache _cache;

    public ClassCacheInvalidator(IDistributedCache cache) => _cache = cache;

    public async Task InvalidateAsync(int? classId = null)
    {
        await _cache.RemoveAsync(CacheKeys.Classes.All);
        if (classId.HasValue)
            await _cache.RemoveAsync(CacheKeys.Classes.Detail(classId.Value));
    }
}

public record ExternalStudentDto(int Id, string StudentCode, string FullName, string Email, string? Phone);

public interface IStudentApiClient
{
    Task<ExternalStudentDto?> GetByIdAsync(int id);
    Task<IEnumerable<ExternalStudentDto>> GetAllAsync();
    Task InvalidateAsync(int? studentId = null);
}

public class StudentApiClient : IStudentApiClient
{
    private readonly HttpClient _http;
    private readonly IDistributedCache _cache;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public StudentApiClient(HttpClient http, IDistributedCache cache)
    {
        _http = http;
        _cache = cache;
    }

    public async Task<ExternalStudentDto?> GetByIdAsync(int id)
    {
        var key = CacheKeys.ExternalStudents.ById(id);
        var cached = await _cache.GetJsonAsync<ExternalStudentDto>(key);
        if (cached is not null) return cached;

        var response = await _http.GetAsync($"api/students/{id}");
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync();
        var student = JsonSerializer.Deserialize<ExternalStudentDto>(json, JsonOptions);
        if (student is not null)
            await _cache.SetJsonAsync(key, student, CacheTtl.ExternalApi);

        return student;
    }

    public async Task<IEnumerable<ExternalStudentDto>> GetAllAsync()
    {
        var cached = await _cache.GetJsonAsync<List<ExternalStudentDto>>(CacheKeys.ExternalStudents.All);
        if (cached is not null) return cached;

        var response = await _http.GetAsync("api/students?page=1&pageSize=100");
        if (!response.IsSuccessStatusCode) return [];

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("items", out var items)) return [];

        var students = JsonSerializer.Deserialize<List<ExternalStudentDto>>(items.GetRawText(), JsonOptions) ?? [];
        await _cache.SetJsonAsync(CacheKeys.ExternalStudents.All, students, CacheTtl.ExternalApi);
        foreach (var s in students)
            await _cache.SetJsonAsync(CacheKeys.ExternalStudents.ById(s.Id), s, CacheTtl.ExternalApi);

        return students;
    }

    public async Task InvalidateAsync(int? studentId = null)
    {
        if (studentId.HasValue)
            await _cache.RemoveAsync(CacheKeys.ExternalStudents.ById(studentId.Value));
        await _cache.RemoveAsync(CacheKeys.ExternalStudents.All);
    }
}

public class StudentClassChangedConsumer : IConsumer<StudentClassChangedEvent>
{
    private readonly IClassRepository _repository;
    private readonly IClassCacheInvalidator _cacheInvalidator;
    private readonly IStudentApiClient _studentApi;

    public StudentClassChangedConsumer(
        IClassRepository repository,
        IClassCacheInvalidator cacheInvalidator,
        IStudentApiClient studentApi)
    {
        _repository = repository;
        _cacheInvalidator = cacheInvalidator;
        _studentApi = studentApi;
    }

    public async Task Consume(ConsumeContext<StudentClassChangedEvent> context)
    {
        var e = context.Message;

        if (e.OldClassRoomId is not null)
            await _repository.UnenrollStudentAsync(e.OldClassRoomId.Value, e.StudentId);

        if (e.NewClassRoomId is null)
        {
            await _cacheInvalidator.InvalidateAsync(e.OldClassRoomId);
            await _studentApi.InvalidateAsync(e.StudentId);
            return;
        }

        var enrolledElsewhere = await _repository.GetClassIdByStudentIdAsync(e.StudentId);
        if (enrolledElsewhere is not null && enrolledElsewhere != e.NewClassRoomId)
            await _repository.UnenrollStudentAsync(enrolledElsewhere.Value, e.StudentId);

        if (!await _repository.IsStudentEnrolledAsync(e.NewClassRoomId.Value, e.StudentId))
            await _repository.EnrollStudentAsync(e.NewClassRoomId.Value, e.StudentId);

        await _cacheInvalidator.InvalidateAsync(e.NewClassRoomId);
        if (e.OldClassRoomId is not null)
            await _cacheInvalidator.InvalidateAsync(e.OldClassRoomId);
        await _studentApi.InvalidateAsync(e.StudentId);
    }
}

public class StudentDeletedEnrollmentConsumer : IConsumer<StudentDeletedEvent>
{
    private readonly IClassRepository _repository;
    private readonly IClassCacheInvalidator _cacheInvalidator;
    private readonly IStudentApiClient _studentApi;

    public StudentDeletedEnrollmentConsumer(
        IClassRepository repository,
        IClassCacheInvalidator cacheInvalidator,
        IStudentApiClient studentApi)
    {
        _repository = repository;
        _cacheInvalidator = cacheInvalidator;
        _studentApi = studentApi;
    }

    public async Task Consume(ConsumeContext<StudentDeletedEvent> context)
    {
        var classId = await _repository.GetClassIdByStudentIdAsync(context.Message.StudentId);
        if (classId is not null)
            await _repository.UnenrollStudentAsync(classId.Value, context.Message.StudentId);

        await _cacheInvalidator.InvalidateAsync(classId);
        await _studentApi.InvalidateAsync(context.Message.StudentId);
    }
}

public static class RabbitMqSetup
{
    public static IServiceCollection AddClassMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMassTransit(x =>
        {
            x.AddConsumer<StudentClassChangedConsumer>();
            x.AddConsumer<StudentDeletedEnrollmentConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(
                    configuration["RabbitMQ:Host"] ?? "localhost",
                    configuration["RabbitMQ:VirtualHost"] ?? "/",
                    h =>
                    {
                        h.Username(configuration["RabbitMQ:Username"] ?? "guest");
                        h.Password(configuration["RabbitMQ:Password"] ?? "guest");
                    });
                cfg.ConfigureEndpoints(context);
            });
        });
        return services;
    }
}
