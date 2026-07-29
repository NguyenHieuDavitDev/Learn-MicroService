namespace ChaptersService.Entities;

/// <summary>Trạng thái chương học (TINYINT).</summary>
public enum ChapterStatus : byte
{
    Draft = 1,
    Published = 2,
    Archived = 3,
}

/// <summary>
/// Chương học thuộc một khoá học (CourseId → CoursesService).
/// </summary>
public class Chapter
{
    public Guid Id { get; set; }
    /// <summary>Id khoá học (Courses.Id).</summary>
    public Guid CourseId { get; set; }
    /// <summary>Số thứ tự chương trong khoá (duy nhất theo CourseId).</summary>
    public int ChapterNumber { get; set; }
    public string Title { get; set; } = "";
    public string? Summary { get; set; }
    public string? Content { get; set; }
    /// <summary>Thời lượng ước tính (phút).</summary>
    public int? DurationMinutes { get; set; }
    /// <summary>Thứ tự hiển thị (có thể khác ChapterNumber).</summary>
    public int SortOrder { get; set; }
    public ChapterStatus Status { get; set; } = ChapterStatus.Draft;
    public bool IsRequired { get; set; } = true;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
