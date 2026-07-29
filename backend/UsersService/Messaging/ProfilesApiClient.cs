namespace UsersService.Messaging;

public record EnsureProfileRequest(Guid UserId, string FullName, string? Email);
public record SyncBasicProfileRequest(Guid UserId, string FullName, string? Email);

public interface IProfilesApiClient
{
    Task EnsureProfileAsync(Guid userId, string fullName, string? email);
    Task SyncBasicAsync(Guid userId, string fullName, string? email);
}

public class ProfilesApiClient : IProfilesApiClient
{
    private readonly HttpClient _http;

    public ProfilesApiClient(HttpClient http) => _http = http;

    public async Task EnsureProfileAsync(Guid userId, string fullName, string? email)
    {
        await _http.PostAsJsonAsync("api/userprofiles/ensure", new EnsureProfileRequest(userId, fullName, email));
    }

    public async Task SyncBasicAsync(Guid userId, string fullName, string? email)
    {
        await _http.PostAsJsonAsync("api/userprofiles/sync-basic", new SyncBasicProfileRequest(userId, fullName, email));
    }
}
