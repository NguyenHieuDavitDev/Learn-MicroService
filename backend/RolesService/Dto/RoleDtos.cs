namespace RolesService.Dto;

public record RolePermissionItemDto(Guid Id, string Code, string Description);

public record RoleDto(
    int Id,
    string Name,
    string Description,
    bool IsActive,
    DateTime CreatedAt,
    IReadOnlyList<Guid> PermissionIds,
    IReadOnlyList<RolePermissionItemDto> Permissions);

public record CreateRoleDto(
    string Name,
    string Description,
    IReadOnlyList<Guid>? PermissionIds = null);

public record UpdateRoleDto(
    string? Name,
    string? Description,
    bool? IsActive,
    IReadOnlyList<Guid>? PermissionIds = null);
