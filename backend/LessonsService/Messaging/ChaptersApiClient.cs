namespace LessonsService.Messaging;

public record ExternalChapterDto(
    Guid Id,
    Guid CourseId,
    string? CourseName,
    Guid? StaffId,
    string? StaffFullName,
    int ChapterNumber,
    string Title);

public interface IChaptersApiClient
{
    Task<ExternalChapterDto?> GetByIdAsync(Guid id);
    Task<List<ExternalChapterDto>> GetAllAsync();
    Task<Dictionary<Guid, ExternalChapterDto>> GetMapAsync();
}

public class ChaptersApiClient(HttpClient http) : IChaptersApiClient
{
    public async Task<ExternalChapterDto?> GetByIdAsync(Guid id)
    {
        try { return await http.GetFromJsonAsync<ExternalChapterDto>($"api/chapters/{id}"); }
        catch { return null; }
    }

    public async Task<List<ExternalChapterDto>> GetAllAsync()
    {
        try { return await http.GetFromJsonAsync<List<ExternalChapterDto>>("api/chapters") ?? []; }
        catch { return []; }
    }

    public async Task<Dictionary<Guid, ExternalChapterDto>> GetMapAsync() =>
        (await GetAllAsync()).ToDictionary(x => x.Id);
}
