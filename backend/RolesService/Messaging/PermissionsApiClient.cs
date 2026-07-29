namespace RolesService.Messaging;

public record ExternalPermissionDto(
    Guid Id,
    string Code,
    string Description,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public interface IPermissionsApiClient
{
    Task<List<ExternalPermissionDto>> GetAllAsync();
    Task<ExternalPermissionDto?> GetByIdAsync(Guid id);
    Task<(bool Ok, string? Error, List<ExternalPermissionDto> Found)> ValidateIdsAsync(IReadOnlyList<Guid> ids);
}

public class PermissionsApiClient : IPermissionsApiClient
{
    private readonly HttpClient _http;

    public PermissionsApiClient(HttpClient http) => _http = http;

    public async Task<List<ExternalPermissionDto>> GetAllAsync()
    {
        var response = await _http.GetAsync("api/permissions");
        if (!response.IsSuccessStatusCode) return [];
        return await response.Content.ReadFromJsonAsync<List<ExternalPermissionDto>>() ?? [];
    }

    public async Task<ExternalPermissionDto?> GetByIdAsync(Guid id)
    {
        var response = await _http.GetAsync($"api/permissions/{id}");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ExternalPermissionDto>();
    }

    public async Task<(bool Ok, string? Error, List<ExternalPermissionDto> Found)> ValidateIdsAsync(IReadOnlyList<Guid> ids)
    {
        if (ids.Count == 0) return (true, null, []);

        var unique = ids.Distinct().ToList();
        var all = await GetAllAsync();
        if (all.Count == 0 && unique.Count > 0)
            return (false, "Không kết nối được PermissionsService để xác thực quyền", []);

        var byId = all.ToDictionary(p => p.Id);
        var missing = unique.Where(id => !byId.ContainsKey(id)).ToList();
        if (missing.Count > 0)
            return (false, $"Permission không tồn tại: {string.Join(", ", missing)}", []);

        return (true, null, unique.Select(id => byId[id]).ToList());
    }
}
