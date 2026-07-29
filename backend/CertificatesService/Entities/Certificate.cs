namespace CertificatesService.Entities;

/// <summary>Loại chứng chỉ (TINYINT).</summary>
public enum CertificateType : byte
{
    Professional = 1,
    Language = 2,
    It = 3,
    SoftSkill = 4,
    Other = 5,
}

/// <summary>
/// Chứng chỉ của nhân viên (StaffId → Users/UserProfiles).
/// </summary>
public class Certificate
{
    public Guid Id { get; set; }
    /// <summary>UserId nhân viên (UserProfiles.UserId).</summary>
    public Guid StaffId { get; set; }
    public string CertificateName { get; set; } = "";
    public string CertificateNumber { get; set; } = "";
    public CertificateType CertificateType { get; set; }
    public string IssuedBy { get; set; } = "";
    public DateOnly IssuedDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? FileUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
