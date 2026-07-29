using System.Text.Json;

namespace UsersService.Messaging;

public record ExternalStudentDto(
    int Id,
    string StudentCode,
    string FullName,
    string Email);

public interface IStudentApiClient
{
    Task<ExternalStudentDto?> GetByIdAsync(int id);
    Task<List<ExternalStudentDto>> GetManyAsync(int pageSize = 200);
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
        return await response.Content.ReadFromJsonAsync<ExternalStudentDto>(JsonOptions);
    }

    public async Task<List<ExternalStudentDto>> GetManyAsync(int pageSize = 200)
    {
        var response = await _http.GetAsync($"api/students/paged?page=1&pageSize={pageSize}");
        if (!response.IsSuccessStatusCode) return [];

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("items", out var items)) return [];

        return JsonSerializer.Deserialize<List<ExternalStudentDto>>(items.GetRawText(), JsonOptions) ?? [];
    }
}
