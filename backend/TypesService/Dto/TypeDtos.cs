namespace TypesService.Dto;

public record TypeDto(
    Guid Id,
    string Name,
    string Description,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record CreateTypeDto(string Name, string? Description);

public record UpdateTypeDto(string? Name, string? Description);
