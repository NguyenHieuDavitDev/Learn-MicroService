namespace UserProfilesService.Entities;

public static class Genders
{
    public const byte Unknown = 0;
    public const byte Male = 1;
    public const byte Female = 2;
    public const byte Other = 3;
}

public static class MaritalStatuses
{
    public const byte Unknown = 0;
    public const byte Single = 1;
    public const byte Married = 2;
    public const byte Divorced = 3;
    public const byte Widowed = 4;
}

public class UserProfile
{
    public Guid Id { get; set; }
    /// <summary>Id tài khoản từ UsersService — tham chiếu logic, không FK SQL.</summary>
    public Guid UserId { get; set; }
    public string FullName { get; set; } = "";
    public DateOnly? DateOfBirth { get; set; }
    public byte Gender { get; set; } = Genders.Unknown;
    public string? IdentityNumber { get; set; }
    public DateOnly? IdentityIssuedDate { get; set; }
    public string? IdentityIssuedPlace { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? ProvinceCode { get; set; }
    public string? WardCode { get; set; }
    public string? Nationality { get; set; }
    public string? Ethnicity { get; set; }
    public string? Religion { get; set; }
    public byte MaritalStatus { get; set; } = MaritalStatuses.Unknown;
    public string? AvatarUrl { get; set; }
    /// <summary>JSON thứ tự section CV.</summary>
    public string? CvLayoutJson { get; set; }
    /// <summary>JSON nội dung CV (jobTitle, objective, skills, interests, education, experience).</summary>
    public string? CvContentJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
