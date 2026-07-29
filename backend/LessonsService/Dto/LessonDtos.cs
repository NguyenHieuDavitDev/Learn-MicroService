using LessonsService.Entities;

namespace LessonsService.Dto;

public record LessonDto(
    Guid Id,
    Guid ChapterId,
    string? ChapterTitle,
    Guid? CourseId,
    string? CourseName,
    Guid? StaffId,
    string? StaffFullName,
    int LessonNumber,
    string Title,
    string? Summary,
    string? Content,
    string? VideoUrl,
    string? MaterialUrl,
    int? DurationMinutes,
    int SortOrder,
    byte Status,
    string StatusLabel,
    bool IsPreview,
    bool IsRequired,
    string? Note,
    DateTime CreatedAt);

public record CreateLessonDto(
    Guid ChapterId,
    int LessonNumber,
    string Title,
    string? Summary,
    string? Content,
    string? VideoUrl,
    string? MaterialUrl,
    int? DurationMinutes,
    int? SortOrder,
    byte Status,
    bool IsPreview,
    bool IsRequired,
    string? Note);

public record UpdateLessonDto(
    Guid ChapterId,
    int LessonNumber,
    string Title,
    string? Summary,
    string? Content,
    string? VideoUrl,
    string? MaterialUrl,
    int? DurationMinutes,
    int? SortOrder,
    byte Status,
    bool IsPreview,
    bool IsRequired,
    string? Note);

public static class LessonLabels
{
    public static string StatusOf(LessonStatus status) => status switch
    {
        LessonStatus.Draft => "Nháp",
        LessonStatus.Published => "Đã xuất bản",
        LessonStatus.Archived => "Lưu trữ",
        _ => "Không xác định",
    };

    public static bool IsValidStatus(byte value) =>
        Enum.IsDefined(typeof(LessonStatus), value);
}
