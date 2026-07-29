namespace QaService.Entities;

/// <summary>Chủ đề hỏi đáp (TINYINT).</summary>
public enum QaCategory : byte
{
    General = 1,
    Admission = 2,
    Training = 3,
    Technical = 4,
    Other = 5,
}

/// <summary>Trạng thái hỏi đáp (TINYINT).</summary>
public enum QaStatus : byte
{
    Pending = 1,
    Answered = 2,
    Published = 3,
    Closed = 4,
}

/// <summary>
/// Câu hỏi — đáp (AskerId / ResponderId → Users).
/// </summary>
public class QaItem
{
    public Guid Id { get; set; }
    /// <summary>Người hỏi.</summary>
    public Guid AskerId { get; set; }
    /// <summary>Người trả lời (null nếu chưa trả lời).</summary>
    public Guid? ResponderId { get; set; }
    public string Question { get; set; } = "";
    public string? Answer { get; set; }
    public QaCategory Category { get; set; } = QaCategory.General;
    public QaStatus Status { get; set; } = QaStatus.Pending;
    public int SortOrder { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsPublic { get; set; } = true;
    public string? Tags { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AnsweredAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
