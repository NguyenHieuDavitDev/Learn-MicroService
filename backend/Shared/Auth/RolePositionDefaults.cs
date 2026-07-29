namespace Shared.Auth;

/// <summary>
/// Map Role hệ thống → mã chức vụ mặc định (tự động gán khi tạo/đổi role).
/// </summary>
public static class RolePositionDefaults
{
    public static readonly IReadOnlyDictionary<string, string[]> PositionCodesByRole =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [AppRoles.Admin] = ["DIRECTOR"],
            [AppRoles.Teacher] = ["LECTURER"],
            [AppRoles.Student] = ["LEARNER"],
        };

    public static IReadOnlyList<string> GetPositionCodes(string? roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName)) return [];
        return PositionCodesByRole.TryGetValue(roleName.Trim(), out var codes) ? codes : [];
    }
}
