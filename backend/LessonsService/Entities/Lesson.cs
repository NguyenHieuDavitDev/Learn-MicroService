namespace LessonsService.Entities;

public enum LessonStatus : byte
{
    Draft = 1,
    Published = 2,
    Archived = 3,
}

/// <summary>Bài học thuộc một chương (ChapterId → ChaptersService).</summary>
public class Lesson
{
    public Guid Id { get; set; }
    public Guid ChapterId { get; set; }
    public int LessonNumber { get; set; }
    public string Title { get; set; } = "";
    public string? Summary { get; set; }
    public string? Content { get; set; }
    public string? VideoUrl { get; set; }
    public string? MaterialUrl { get; set; }
    public int? DurationMinutes { get; set; }
    public int SortOrder { get; set; }
    public LessonStatus Status { get; set; } = LessonStatus.Draft;
    public bool IsPreview { get; set; }
    public bool IsRequired { get; set; } = true;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
