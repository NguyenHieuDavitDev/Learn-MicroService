namespace ExperiencesService.Entities;

/// <summary>
/// Kinh nghiệm làm việc của nhân viên (StaffId → Users/UserProfiles).
/// </summary>
public class Experience
{
    public Guid Id { get; set; }
    /// <summary>UserId nhân viên (UserProfiles.UserId).</summary>
    public Guid StaffId { get; set; }
    public string Workplace { get; set; } = "";
    public string Position { get; set; } = "";
    public int IcuExperienceYears { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string Description { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
