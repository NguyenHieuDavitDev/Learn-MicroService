using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace StudentService.Services;

public record ExternalClassRoomDto(
    int Id,
    string ClassCode,
    string Name
);

public interface IClassApiClient
{
    Task<ExternalClassRoomDto?> GetByIdAsync(int id);
    Task<IEnumerable<ExternalClassRoomDto>> GetAllAsync();
    void Invalidate(int classId);
    void InvalidateAll();
}

public class ClassApiClient : IClassApiClient
{
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);
    private const string AllClassesKey = "classes:all";

    public ClassApiClient(HttpClient http, IMemoryCache cache)
    {
        _http = http;
        _cache = cache;
    }

    public async Task<ExternalClassRoomDto?> GetByIdAsync(int id)
    {
        if (_cache.TryGetValue($"class:{id}", out ExternalClassRoomDto? cached))
            return cached;

        var cls = await FetchByIdAsync(id);
        if (cls is not null)
            _cache.Set($"class:{id}", cls, CacheTtl);

        return cls;
    }

    public async Task<IEnumerable<ExternalClassRoomDto>> GetAllAsync()
    {
        if (_cache.TryGetValue(AllClassesKey, out List<ExternalClassRoomDto>? cached) && cached is not null)
            return cached;

        var classes = await _http.GetFromJsonAsync<List<ExternalClassRoomDto>>("api/classes", JsonOptions) ?? [];
        _cache.Set(AllClassesKey, classes, CacheTtl);
        foreach (var c in classes)
            _cache.Set($"class:{c.Id}", c, CacheTtl);

        return classes;
    }

    public void Invalidate(int classId)
    {
        _cache.Remove($"class:{classId}");
        _cache.Remove(AllClassesKey);
    }

    public void InvalidateAll() => _cache.Remove(AllClassesKey);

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
