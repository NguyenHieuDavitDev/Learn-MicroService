using ResearchWorksService.Entities;

namespace ResearchWorksService.Dto;

public record ResearchWorkDto(
    Guid Id,
    Guid StaffId,
    string? StaffFullName,
    string Title,
    byte ResearchType,
    string ResearchTypeLabel,
    string Role,
    string Organization,
    DateOnly? PublishedDate,
    string Description,
    string? FileUrl,
    DateTime CreatedAt);

public record CreateResearchWorkDto(
    Guid StaffId,
    string Title,
    byte ResearchType,
    string? Role,
    string? Organization,
    DateOnly? PublishedDate,
    string? Description,
    string? FileUrl);

public record UpdateResearchWorkDto(
    Guid StaffId,
    string Title,
    byte ResearchType,
    string? Role,
    string? Organization,
    DateOnly? PublishedDate,
    string? Description,
    string? FileUrl);

public static class ResearchWorkLabels
{
    public static string TypeOf(ResearchType type) => type switch
    {
        ResearchType.Paper => "Bài báo khoa học",
        ResearchType.Project => "Đề tài / NCKH",
        ResearchType.Book => "Sách / chương sách",
        ResearchType.Conference => "Hội nghị / hội thảo",
        ResearchType.Other => "Khác",
        _ => "Không xác định",
    };

    public static bool IsValidType(byte value) =>
        Enum.IsDefined(typeof(ResearchType), value);
}
