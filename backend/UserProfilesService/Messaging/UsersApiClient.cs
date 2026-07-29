namespace UserProfilesService.Messaging;

public record ExternalUserDto(
    Guid Id,
    string Username,
    string Email,
    string FullName);

public record SyncUserDisplayDto(string? FullName, string? Email);

public interface IUsersApiClient
{
    Task<ExternalUserDto?> GetByIdAsync(Guid id);
    Task<ExternalUserDto?> GetByUsernameAsync(string username);
    Task<List<ExternalUserDto>> GetAllAsync();
    Task<bool> SyncDisplayAsync(Guid userId, string fullName, string? email);
}

public class UsersApiClient : IUsersApiClient
{
    private readonly HttpClient _http;

    public UsersApiClient(HttpClient http) => _http = http;

    public async Task<ExternalUserDto?> GetByIdAsync(Guid id)
    {
        var response = await _http.GetAsync($"api/users/{id}");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ExternalUserDto>();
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

    public async Task<bool> SyncDisplayAsync(Guid userId, string fullName, string? email)
    {
        var response = await _http.PatchAsJsonAsync(
            $"api/users/{userId}/display",
            new SyncUserDisplayDto(fullName, email));
        return response.IsSuccessStatusCode;
    }
}
