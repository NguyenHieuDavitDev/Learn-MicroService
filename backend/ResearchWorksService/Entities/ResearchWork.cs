namespace ResearchWorksService.Entities;

/// <summary>Loại công trình nghiên cứu (TINYINT).</summary>
public enum ResearchType : byte
{
    Paper = 1,
    Project = 2,
    Book = 3,
    Conference = 4,
    Other = 5,
}

/// <summary>
/// Công trình nghiên cứu của nhân viên (StaffId → Users/UserProfiles).
/// </summary>
public class ResearchWork
{
    public Guid Id { get; set; }
    /// <summary>UserId nhân viên (UserProfiles.UserId).</summary>
    public Guid StaffId { get; set; }
    public string Title { get; set; } = "";
    public ResearchType ResearchType { get; set; }
    public string Role { get; set; } = "";
    public string Organization { get; set; } = "";
    public DateOnly? PublishedDate { get; set; }
    public string Description { get; set; } = "";
    public string? FileUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
