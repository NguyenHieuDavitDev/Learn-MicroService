namespace UsersService.Messaging;

public record ExternalPositionDto(
    Guid Id,
    string Code,
    string Name,
    string Description,
    int Level,
    bool IsManagement,
    string? DefaultRoleName,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<Guid> PermissionIds,
    IReadOnlyList<ExternalPositionPermissionDto> Permissions);

public record ExternalPositionPermissionDto(Guid Id, string Code, string Description);

public interface IPositionsApiClient
{
    Task<List<ExternalPositionDto>> GetAllAsync();
    Task<List<ExternalPositionDto>> ResolveAsync(IReadOnlyList<Guid> ids);
    Task<List<ExternalPositionDto>> ResolveByCodesAsync(IReadOnlyList<string> codes);
}

public class PositionsApiClient : IPositionsApiClient
{
    private readonly HttpClient _http;

    public PositionsApiClient(HttpClient http) => _http = http;

    public async Task<List<ExternalPositionDto>> GetAllAsync()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<ExternalPositionDto>>("api/positions") ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<ExternalPositionDto>> ResolveAsync(IReadOnlyList<Guid> ids)
    {
        if (ids.Count == 0) return [];
        try
        {
            var response = await _http.PostAsJsonAsync("api/positions/resolve", new { ids });
            if (!response.IsSuccessStatusCode) return [];
            return await response.Content.ReadFromJsonAsync<List<ExternalPositionDto>>() ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task<List<ExternalPositionDto>> ResolveByCodesAsync(IReadOnlyList<string> codes)
    {
        if (codes.Count == 0) return [];
        var all = await GetAllAsync();
        var set = codes.Select(c => c.Trim().ToUpperInvariant()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return all.Where(p => set.Contains(p.Code)).ToList();
    }
}
