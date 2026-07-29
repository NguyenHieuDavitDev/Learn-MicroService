namespace ResearchWorksService.Messaging;

public record ExternalUserDto(Guid Id, string Username, string FullName, string? Email);

public interface IUsersApiClient
{
    Task<ExternalUserDto?> GetByIdAsync(Guid id);
    Task<ExternalUserDto?> GetByUsernameAsync(string username);
    Task<List<ExternalUserDto>> GetAllAsync();
    Task<Dictionary<Guid, string>> GetNameMapAsync();
}

public class UsersApiClient : IUsersApiClient
{
    private readonly HttpClient _http;

    public UsersApiClient(HttpClient http) => _http = http;

    public async Task<ExternalUserDto?> GetByIdAsync(Guid id)
    {
        try
        {
            return await _http.GetFromJsonAsync<ExternalUserDto>($"api/users/{id}");
        }
        catch
        {
            return null;
        }
    }

    public async Task<ExternalUserDto?> GetByUsernameAsync(string username)
    {
        var all = await GetAllAsync();
        return all.FirstOrDefault(u =>
            string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<List<ExternalUserDto>> GetAllAsync()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<ExternalUserDto>>("api/users") ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task<Dictionary<Guid, string>> GetNameMapAsync()
    {
        var list = await GetAllAsync();
        return list.ToDictionary(u => u.Id, u => u.FullName);
    }
}
