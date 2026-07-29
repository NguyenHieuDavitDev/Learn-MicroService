namespace CoursesService.Entities;

/// <summary>Loại khoá học / đào tạo (TINYINT).</summary>
public enum CourseType : byte
{
    Professional = 1,
    Management = 2,
    Language = 3,
    It = 4,
    SoftSkill = 5,
    PoliticalTheory = 6,
    Other = 7,
}

/// <summary>Trạng thái tham gia khoá học (TINYINT).</summary>
public enum CourseStatus : byte
{
    Registered = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4,
}

/// <summary>
/// Khoá học / bồi dưỡng của nhân viên (StaffId → Users/UserProfiles).
/// </summary>
public class Course
{
    public Guid Id { get; set; }
    /// <summary>UserId nhân viên (UserProfiles.UserId).</summary>
    public Guid StaffId { get; set; }
    public string CourseName { get; set; } = "";
    public CourseType CourseType { get; set; }
    /// <summary>Đơn vị tổ chức / đào tạo.</summary>
    public string TrainingProvider { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    /// <summary>Thời lượng (giờ).</summary>
    public int? DurationHours { get; set; }
    public string? Location { get; set; }
    /// <summary>Chi phí (VND).</summary>
    public decimal? Cost { get; set; }
    /// <summary>Nguồn kinh phí (tự túc / cơ quan / học bổng...).</summary>
    public string? FundingSource { get; set; }
    /// <summary>Kết quả (Giỏi / Khá / Đạt...).</summary>
    public string? Result { get; set; }
    public CourseStatus Status { get; set; } = CourseStatus.Registered;
    /// <summary>Có cấp chứng chỉ/chứng nhận khi hoàn thành.</summary>
    public bool CertificateIssued { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
