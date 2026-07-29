namespace AuthService.Messaging;

public record ExternalUserPositionDto(Guid Id, string Code, string Name, bool IsManagement);

public record ExternalUserDto(
    Guid Id,
    string Username,
    string Email,
    string FullName,
    string Role,
    int RoleId,
    byte Status,
    bool IsLocked,
    int FailedLoginCount,
    DateTime? LastLoginAt,
    DateTime? LastPasswordChangedAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    int? StudentId,
    string? StudentCode,
    string? StudentName,
    IReadOnlyList<Guid>? PositionIds = null,
    IReadOnlyList<ExternalUserPositionDto>? Positions = null,
    IReadOnlyList<string>? PermissionCodes = null)
{
    public bool IsActive => Status == 1 && !IsLocked;
}

public record VerifyCredentialsRequest(string Username, string Password);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public interface IUsersApiClient
{
    Task<(ExternalUserDto? User, string? Error)> VerifyCredentialsAsync(string username, string password);
    Task<ExternalUserDto?> GetByIdAsync(Guid id);
    Task<ExternalUserDto?> ChangePasswordAsync(Guid id, string currentPassword, string newPassword);
}

public class UsersApiClient : IUsersApiClient
{
    private readonly HttpClient _http;

    public UsersApiClient(HttpClient http) => _http = http;

    public async Task<(ExternalUserDto? User, string? Error)> VerifyCredentialsAsync(string username, string password)
    {
        var response = await _http.PostAsJsonAsync("api/users/verify", new VerifyCredentialsRequest(username, password));
        if (response.IsSuccessStatusCode)
            return (await response.Content.ReadFromJsonAsync<ExternalUserDto>(), null);

        var message = await ReadErrorMessageAsync(response);
        if ((int)response.StatusCode >= 500)
            return (null, message ?? "Lỗi hệ thống đăng nhập, vui lòng thử lại sau");

        return (null, message ?? "Tên đăng nhập hoặc mật khẩu không đúng");
    }

    private static async Task<string?> ReadErrorMessageAsync(HttpResponseMessage response)
    {
        try
        {
            var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
            return body?.GetValueOrDefault("message");
        }
        catch
        {
            return null;
        }
    }

    public async Task<ExternalUserDto?> GetByIdAsync(Guid id)
    {
        var response = await _http.GetAsync($"api/users/{id}");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ExternalUserDto>();
    }

    public async Task<ExternalUserDto?> ChangePasswordAsync(Guid id, string currentPassword, string newPassword)
    {
        var response = await _http.PostAsJsonAsync(
            $"api/users/{id}/change-password",
            new ChangePasswordRequest(currentPassword, newPassword));
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<ExternalUserDto>();
    }
}
