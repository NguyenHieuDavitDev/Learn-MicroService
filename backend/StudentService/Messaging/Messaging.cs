using System.Text.Json;
using MassTransit;
using Microsoft.Extensions.Caching.Distributed;
using Shared.Cache;
using Shared.Events;
using StudentService.Repositories;

namespace StudentService.Messaging;

public record ExternalClassRoomDto(int Id, string ClassCode, string Name);

public interface IClassApiClient
{
    Task<ExternalClassRoomDto?> GetByIdAsync(int id);
    Task<IEnumerable<ExternalClassRoomDto>> GetAllAsync();
    Task InvalidateAsync(int classId);
    Task InvalidateAllAsync();
}

public class ClassApiClient : IClassApiClient
{
    private readonly HttpClient _http;
    private readonly IDistributedCache _cache;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ClassApiClient(HttpClient http, IDistributedCache cache)
    {
        _http = http;
        _cache = cache;
    }

    public async Task<ExternalClassRoomDto?> GetByIdAsync(int id)
    {
        var key = CacheKeys.Classes.ExternalById(id);
        var cached = await _cache.GetJsonAsync<ExternalClassRoomDto>(key);
        if (cached is not null) return cached;

        var cls = await FetchByIdAsync(id);
        if (cls is not null)
            await _cache.SetJsonAsync(key, cls, CacheTtl.ExternalApi);

        return cls;
    }

    public async Task<IEnumerable<ExternalClassRoomDto>> GetAllAsync()
    {
        var cached = await _cache.GetJsonAsync<List<ExternalClassRoomDto>>(CacheKeys.Classes.ExternalAll);
        if (cached is not null) return cached;

        var classes = await _http.GetFromJsonAsync<List<ExternalClassRoomDto>>("api/classes", JsonOptions) ?? [];
        await _cache.SetJsonAsync(CacheKeys.Classes.ExternalAll, classes, CacheTtl.ExternalApi);
        foreach (var c in classes)
            await _cache.SetJsonAsync(CacheKeys.Classes.ExternalById(c.Id), c, CacheTtl.ExternalApi);

        return classes;
    }

    public async Task InvalidateAsync(int classId)
    {
        await _cache.RemoveAsync(CacheKeys.Classes.ExternalById(classId));
        await _cache.RemoveAsync(CacheKeys.Classes.ExternalAll);
    }

    public Task InvalidateAllAsync() => _cache.RemoveAsync(CacheKeys.Classes.ExternalAll);

    private async Task<ExternalClassRoomDto?> FetchByIdAsync(int id)
    {
        var response = await _http.GetAsync($"api/classes/{id}");
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        return new ExternalClassRoomDto(
            root.GetProperty("id").GetInt32(),
            root.GetProperty("classCode").GetString() ?? "",
            root.GetProperty("name").GetString() ?? ""
        );
    }
}

public interface IStudentCacheInvalidator
{
    Task InvalidateAsync(int? studentId = null);
}

public class StudentCacheInvalidator : IStudentCacheInvalidator
{
    private readonly IDistributedCache _cache;

    public StudentCacheInvalidator(IDistributedCache cache) => _cache = cache;

    public async Task InvalidateAsync(int? studentId = null)
    {
        if (studentId.HasValue)
            await _cache.RemoveAsync(CacheKeys.Students.ById(studentId.Value));

        for (var page = 1; page <= 20; page++)
        {
            await _cache.RemoveAsync(CacheKeys.Students.Paged(page, 20));
            await _cache.RemoveAsync(CacheKeys.Students.Paged(page, 100));
        }
    }
}

public class StudentEnrolledSyncConsumer : IConsumer<StudentEnrolledEvent>
{
    private readonly IStudentRepository _repository;
    private readonly IStudentCacheInvalidator _cacheInvalidator;

    public StudentEnrolledSyncConsumer(IStudentRepository repository, IStudentCacheInvalidator cacheInvalidator)
    {
        _repository = repository;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task Consume(ConsumeContext<StudentEnrolledEvent> context)
    {
        var e = context.Message;
        var student = await _repository.GetByIdAsync(e.StudentId);
        if (student is null || student.ClassRoomId == e.ClassId) return;

        await _repository.UpdateClassAssignmentAsync(e.StudentId, e.ClassId, e.ClassCode, e.ClassName);
        await _cacheInvalidator.InvalidateAsync(e.StudentId);
    }
}

public class StudentUnenrolledSyncConsumer : IConsumer<StudentUnenrolledEvent>
{
    private readonly IStudentRepository _repository;
    private readonly IStudentCacheInvalidator _cacheInvalidator;

    public StudentUnenrolledSyncConsumer(IStudentRepository repository, IStudentCacheInvalidator cacheInvalidator)
    {
        _repository = repository;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task Consume(ConsumeContext<StudentUnenrolledEvent> context)
    {
        var e = context.Message;
        var student = await _repository.GetByIdAsync(e.StudentId);
        if (student is null || student.ClassRoomId != e.ClassId) return;

        await _repository.UpdateClassAssignmentAsync(e.StudentId, null, null, null);
        await _cacheInvalidator.InvalidateAsync(e.StudentId);
    }
}

public class ClassUpdatedSyncConsumer : IConsumer<ClassUpdatedEvent>
{
    private readonly IStudentRepository _repository;
    private readonly IClassApiClient _classApi;
    private readonly IStudentCacheInvalidator _cacheInvalidator;

    public ClassUpdatedSyncConsumer(
        IStudentRepository repository,
        IClassApiClient classApi,
        IStudentCacheInvalidator cacheInvalidator)
    {
        _repository = repository;
        _classApi = classApi;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task Consume(ConsumeContext<ClassUpdatedEvent> context)
    {
        var e = context.Message;
        await _repository.UpdateClassInfoByClassRoomIdAsync(e.ClassId, e.ClassCode, e.Name);
        await _classApi.InvalidateAsync(e.ClassId);
        await _cacheInvalidator.InvalidateAsync();
    }
}

public class ClassDeletedSyncConsumer : IConsumer<ClassDeletedEvent>
{
    private readonly IStudentRepository _repository;
    private readonly IClassApiClient _classApi;
    private readonly IStudentCacheInvalidator _cacheInvalidator;

    public ClassDeletedSyncConsumer(
        IStudentRepository repository,
        IClassApiClient classApi,
        IStudentCacheInvalidator cacheInvalidator)
    {
        _repository = repository;
        _classApi = classApi;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task Consume(ConsumeContext<ClassDeletedEvent> context)
    {
        var e = context.Message;
        await _repository.ClearClassByClassRoomIdAsync(e.ClassId);
        await _classApi.InvalidateAsync(e.ClassId);
        await _cacheInvalidator.InvalidateAsync();
    }
}

public static class RabbitMqSetup
{
    public static IServiceCollection AddStudentMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMassTransit(x =>
        {
            x.AddConsumer<StudentEnrolledSyncConsumer>();
            x.AddConsumer<StudentUnenrolledSyncConsumer>();
            x.AddConsumer<ClassUpdatedSyncConsumer>();
            x.AddConsumer<ClassDeletedSyncConsumer>();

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
