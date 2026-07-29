namespace UserProfilesService.Dto;

public record UserProfileDto(
    Guid Id,
    Guid UserId,
    string? Username,
    string FullName,
    DateOnly? DateOfBirth,
    byte Gender,
    string? IdentityNumber,
    DateOnly? IdentityIssuedDate,
    string? IdentityIssuedPlace,
    string? PhoneNumber,
    string? Email,
    string? Address,
    string? ProvinceCode,
    string? WardCode,
    string? Nationality,
    string? Ethnicity,
    string? Religion,
    byte MaritalStatus,
    string? AvatarUrl,
    string? CvLayoutJson,
    string? CvContentJson,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record UpsertUserProfileDto(
    string FullName,
    DateOnly? DateOfBirth,
    byte? Gender,
    string? IdentityNumber,
    DateOnly? IdentityIssuedDate,
    string? IdentityIssuedPlace,
    string? PhoneNumber,
    string? Email,
    string? Address,
    string? ProvinceCode,
    string? WardCode,
    string? Nationality,
    string? Ethnicity,
    string? Religion,
    byte? MaritalStatus,
    string? AvatarUrl,
    string? CvLayoutJson,
    string? CvContentJson);

public record UpdateCvDto(string? CvLayoutJson, string? CvContentJson);

public record EnsureProfileDto(Guid UserId, string FullName, string? Email);

public record SyncBasicProfileDto(Guid UserId, string FullName, string? Email);
