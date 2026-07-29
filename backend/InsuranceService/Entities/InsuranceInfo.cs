namespace InsuranceService.Entities;

/// <summary>Loại bảo hiểm (TINYINT).</summary>
public enum InsuranceType : byte
{
    Bhxh = 1,
    Bhyt = 2,
    Occupational = 3,
}

/// <summary>Trạng thái bảo hiểm (TINYINT).</summary>
public enum InsuranceStatus : byte
{
    Draft = 0,
    Active = 1,
    Expired = 2,
    Cancelled = 3,
}

/// <summary>
/// Thông tin BHXH / BHYT / bảo hiểm nghề nghiệp của nhân viên (StaffId → Users/UserProfiles).
/// </summary>
public class InsuranceInfo
{
    public Guid Id { get; set; }
    /// <summary>UserId nhân viên (UserProfiles.UserId).</summary>
    public Guid StaffId { get; set; }
    public string InsuranceNumber { get; set; } = "";
    public InsuranceType InsuranceType { get; set; }
    public string Provider { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal SalaryBase { get; set; }
    public InsuranceStatus Status { get; set; } = InsuranceStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
