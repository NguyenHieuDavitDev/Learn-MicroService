using ChaptersService.Entities;

namespace ChaptersService.Dto;

public record ChapterDto(
    Guid Id,
    Guid CourseId,
    string? CourseName,
    Guid? StaffId,
    string? StaffFullName,
    int ChapterNumber,
    string Title,
    string? Summary,
    string? Content,
    int? DurationMinutes,
    int SortOrder,
    byte Status,
    string StatusLabel,
    bool IsRequired,
    string? Note,
    DateTime CreatedAt);

public record CreateChapterDto(
    Guid CourseId,
    int ChapterNumber,
    string Title,
    string? Summary,
    string? Content,
    int? DurationMinutes,
    int? SortOrder,
    byte Status,
    bool IsRequired,
    string? Note);

public record UpdateChapterDto(
    Guid CourseId,
    int ChapterNumber,
    string Title,
    string? Summary,
    string? Content,
    int? DurationMinutes,
    int? SortOrder,
    byte Status,
    bool IsRequired,
    string? Note);

public static class ChapterLabels
{
    public static string StatusOf(ChapterStatus status) => status switch
    {
        ChapterStatus.Draft => "Nháp",
        ChapterStatus.Published => "Đã xuất bản",
        ChapterStatus.Archived => "Lưu trữ",
        _ => "Không xác định",
    };

    public static bool IsValidStatus(byte value) =>
        Enum.IsDefined(typeof(ChapterStatus), value);
}
