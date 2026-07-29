namespace ChaptersService.Messaging;

public record ExternalCourseDto(
    Guid Id,
    Guid StaffId,
    string? StaffFullName,
    string CourseName);

public interface ICoursesApiClient
{
    Task<ExternalCourseDto?> GetByIdAsync(Guid id);
    Task<ExternalCourseDto?> GetByNameAsync(string courseName);
    Task<List<ExternalCourseDto>> GetAllAsync();
    Task<Dictionary<Guid, ExternalCourseDto>> GetMapAsync();
}

public class CoursesApiClient : ICoursesApiClient
{
    private readonly HttpClient _http;

    public CoursesApiClient(HttpClient http) => _http = http;

    public async Task<ExternalCourseDto?> GetByIdAsync(Guid id)
    {
        try
        {
            return await _http.GetFromJsonAsync<ExternalCourseDto>($"api/courses/{id}");
        }
        catch
        {
            return null;
        }
    }

    public async Task<ExternalCourseDto?> GetByNameAsync(string courseName)
    {
        var all = await GetAllAsync();
        return all.FirstOrDefault(c =>
            string.Equals(c.CourseName, courseName, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<List<ExternalCourseDto>> GetAllAsync()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<ExternalCourseDto>>("api/courses") ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task<Dictionary<Guid, ExternalCourseDto>> GetMapAsync()
    {
        var list = await GetAllAsync();
        return list.ToDictionary(c => c.Id);
    }
}
