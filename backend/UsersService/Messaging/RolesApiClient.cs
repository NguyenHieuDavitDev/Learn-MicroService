namespace UsersService.Messaging;

public record ExternalRolePermissionDto(Guid Id, string Code, string Description);

public record ExternalRoleDto(
    int Id,
    string Name,
    string Description,
    bool IsActive,
    DateTime CreatedAt,
    IReadOnlyList<Guid>? PermissionIds = null,
    IReadOnlyList<ExternalRolePermissionDto>? Permissions = null);

public interface IRolesApiClient
{
    Task<ExternalRoleDto?> GetByNameAsync(string name);
    Task<ExternalRoleDto?> GetByIdAsync(int id);
}

public class RolesApiClient : IRolesApiClient
{
    private readonly HttpClient _http;

    public RolesApiClient(HttpClient http) => _http = http;

    public async Task<ExternalRoleDto?> GetByNameAsync(string name)
    {
        var response = await _http.GetAsync($"api/roles/by-name/{Uri.EscapeDataString(name)}");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ExternalRoleDto>();
    }

    public async Task<ExternalRoleDto?> GetByIdAsync(int id)
    {
        var response = await _http.GetAsync($"api/roles/{id}");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ExternalRoleDto>();
    }
}
