using System.Net.Http.Json;
using System.Text.Json;

namespace ClassService.Services;

public record ExternalStudentDto(
    int Id,
    string StudentCode,
    string FullName,
    string Email,
    string? Phone
);

public interface IStudentApiClient
{
    Task<ExternalStudentDto?> GetByIdAsync(int id);
    Task<IEnumerable<ExternalStudentDto>> GetAllAsync();
}

public class StudentApiClient : IStudentApiClient
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public StudentApiClient(HttpClient http) => _http = http;

    public async Task<ExternalStudentDto?> GetByIdAsync(int id)
    {
        var response = await _http.GetAsync($"api/students/{id}");
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<ExternalStudentDto>(json, JsonOptions);
    }

    public async Task<IEnumerable<ExternalStudentDto>> GetAllAsync()
    {
        var response = await _http.GetAsync("api/students?page=1&pageSize=100");
        if (!response.IsSuccessStatusCode) return [];

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("items", out var items)) return [];

        return JsonSerializer.Deserialize<List<ExternalStudentDto>>(items.GetRawText(), JsonOptions) ?? [];
    }
}
