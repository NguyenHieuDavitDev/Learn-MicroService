namespace PositionsService.Dto;

public record PositionPermissionItemDto(Guid Id, string Code, string Description);

public record PositionDto(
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
    IReadOnlyList<PositionPermissionItemDto> Permissions);

public record CreatePositionDto(
    string Code,
    string Name,
    string? Description,
    int Level,
    bool IsManagement,
    string? DefaultRoleName = null,
    IReadOnlyList<Guid>? PermissionIds = null);

public record UpdatePositionDto(
    string? Code = null,
    string? Name = null,
    string? Description = null,
    int? Level = null,
    bool? IsManagement = null,
    string? DefaultRoleName = null,
    IReadOnlyList<Guid>? PermissionIds = null);

public record ResolvePositionsRequest(IReadOnlyList<Guid> Ids);
