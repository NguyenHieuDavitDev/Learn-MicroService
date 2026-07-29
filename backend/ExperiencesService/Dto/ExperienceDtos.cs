namespace ExperiencesService.Dto;

public record ExperienceDto(
    Guid Id,
    Guid StaffId,
    string? StaffFullName,
    string Workplace,
    string Position,
    int IcuExperienceYears,
    DateOnly StartDate,
    DateOnly? EndDate,
    string Description,
    bool IsCurrent,
    int? DurationMonths,
    DateTime CreatedAt);

public record CreateExperienceDto(
    Guid StaffId,
    string Workplace,
    string Position,
    int IcuExperienceYears,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? Description);

public record UpdateExperienceDto(
    Guid StaffId,
    string Workplace,
    string Position,
    int IcuExperienceYears,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? Description);
