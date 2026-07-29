using System.Security.Claims;

namespace Shared.Auth;

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }

    /// <summary>
    /// Admin quản lý mọi nhân viên; người dùng thường chỉ quản lý hồ sơ của chính mình.
    /// </summary>
    public static bool CanManageStaff(this ClaimsPrincipal user, Guid staffId) =>
        user.IsInRole(AppRoles.Admin) || user.GetUserId() == staffId;

    public static bool HasPermission(this ClaimsPrincipal user, string permissionCode) =>
        user.IsInRole(AppRoles.Admin)
        || user.HasClaim("permission", permissionCode);

    public static IReadOnlyList<string> GetPermissionCodes(this ClaimsPrincipal user) =>
        user.FindAll("permission").Select(c => c.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public static IReadOnlyList<string> GetPositionCodes(this ClaimsPrincipal user) =>
        user.FindAll("position").Select(c => c.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
}
