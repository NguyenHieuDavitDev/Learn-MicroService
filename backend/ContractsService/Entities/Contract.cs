namespace ContractsService.Entities;

/// <summary>
/// Trạng thái hợp đồng (TINYINT).
/// </summary>
public enum ContractStatus : byte
{
    Draft = 0,
    Active = 1,
    Expired = 2,
    Terminated = 3,
}

/// <summary>
/// Hợp đồng lao động — liên kết UserProfiles qua UserId; loại HĐ qua TypeItemId.
/// </summary>
public class Contract
{
    public Guid Id { get; set; }
    public string ContractCode { get; set; } = "";
    /// <summary>UserId của nhân viên (UserProfiles.UserId) — null = chưa gán.</summary>
    public Guid? UserId { get; set; }
    public Guid TypeItemId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal Salary { get; set; }
    public decimal Allowance { get; set; }
    public int WorkingHours { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.Draft;
    public DateOnly? SignedDate { get; set; }
    public string Notes { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
