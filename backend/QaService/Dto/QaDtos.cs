using QaService.Entities;

namespace QaService.Dto;

public record QaItemDto(
    Guid Id,
    Guid AskerId,
    string? AskerFullName,
    Guid? ResponderId,
    string? ResponderFullName,
    string Question,
    string? Answer,
    byte Category,
    string CategoryLabel,
    byte Status,
    string StatusLabel,
    int SortOrder,
    bool IsFeatured,
    bool IsPublic,
    string? Tags,
    string? Note,
    DateTime CreatedAt,
    DateTime? AnsweredAt,
    DateTime? UpdatedAt);

public record CreateQaItemDto(
    Guid AskerId,
    Guid? ResponderId,
    string Question,
    string? Answer,
    byte Category,
    byte Status,
    int? SortOrder,
    bool IsFeatured,
    bool IsPublic,
    string? Tags,
    string? Note);

public record UpdateQaItemDto(
    Guid AskerId,
    Guid? ResponderId,
    string Question,
    string? Answer,
    byte Category,
    byte Status,
    int? SortOrder,
    bool IsFeatured,
    bool IsPublic,
    string? Tags,
    string? Note);

public static class QaLabels
{
    public static string CategoryOf(QaCategory category) => category switch
    {
        QaCategory.General => "Chung",
        QaCategory.Admission => "Tuyển sinh",
        QaCategory.Training => "Đào tạo",
        QaCategory.Technical => "Kỹ thuật",
        QaCategory.Other => "Khác",
        _ => "Không xác định",
    };

    public static string StatusOf(QaStatus status) => status switch
    {
        QaStatus.Pending => "Chờ trả lời",
        QaStatus.Answered => "Đã trả lời",
        QaStatus.Published => "Đã công bố",
        QaStatus.Closed => "Đã đóng",
        _ => "Không xác định",
    };

    public static bool IsValidCategory(byte value) =>
        Enum.IsDefined(typeof(QaCategory), value);

    public static bool IsValidStatus(byte value) =>
        Enum.IsDefined(typeof(QaStatus), value);
}
