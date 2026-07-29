namespace ContractsService.Messaging;

public record TypeItemDto(Guid Id, string Name, string Description);

public interface ITypesApiClient
{
    Task<TypeItemDto?> GetByIdAsync(Guid id);
    Task<TypeItemDto?> GetByNameAsync(string name);
    Task<List<TypeItemDto>> GetAllAsync();
    Task<Dictionary<Guid, string>> GetNameMapAsync();
}

public class TypesApiClient : ITypesApiClient
{
    private readonly HttpClient _http;

    public TypesApiClient(HttpClient http) => _http = http;

    public async Task<TypeItemDto?> GetByIdAsync(Guid id)
    {
        try
        {
            return await _http.GetFromJsonAsync<TypeItemDto>($"api/types/{id}");
        }
        catch
        {
            return null;
        }
    }

    public async Task<TypeItemDto?> GetByNameAsync(string name)
    {
        var all = await GetAllAsync();
        return all.FirstOrDefault(t =>
            string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<List<TypeItemDto>> GetAllAsync()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<TypeItemDto>>("api/types") ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task<Dictionary<Guid, string>> GetNameMapAsync()
    {
        var list = await GetAllAsync();
        return list.ToDictionary(t => t.Id, t => t.Name);
    }
}
