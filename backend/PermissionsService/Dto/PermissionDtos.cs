namespace PermissionsService.Dto;

public record PermissionDto(
    Guid Id,
    string Code,
    string Description,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record CreatePermissionDto(string Code, string Description);

public record UpdatePermissionDto(string? Code, string? Description);
