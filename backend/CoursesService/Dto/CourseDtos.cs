using CoursesService.Entities;

namespace CoursesService.Dto;

public record CourseDto(
    Guid Id,
    Guid StaffId,
    string? StaffFullName,
    string CourseName,
    byte CourseType,
    string CourseTypeLabel,
    string TrainingProvider,
    DateOnly StartDate,
    DateOnly? EndDate,
    int? DurationHours,
    string? Location,
    decimal? Cost,
    string? FundingSource,
    string? Result,
    byte Status,
    string StatusLabel,
    bool CertificateIssued,
    string? Note,
    bool IsOngoing,
    DateTime CreatedAt);

public record CreateCourseDto(
    Guid StaffId,
    string CourseName,
    byte CourseType,
    string? TrainingProvider,
    DateOnly StartDate,
    DateOnly? EndDate,
    int? DurationHours,
    string? Location,
    decimal? Cost,
    string? FundingSource,
    string? Result,
    byte Status,
    bool CertificateIssued,
    string? Note);

public record UpdateCourseDto(
    Guid StaffId,
    string CourseName,
    byte CourseType,
    string? TrainingProvider,
    DateOnly StartDate,
    DateOnly? EndDate,
    int? DurationHours,
    string? Location,
    decimal? Cost,
    string? FundingSource,
    string? Result,
    byte Status,
    bool CertificateIssued,
    string? Note);

public static class CourseLabels
{
    public static string TypeOf(CourseType type) => type switch
    {
        CourseType.Professional => "Chuyên môn / nghiệp vụ",
        CourseType.Management => "Quản lý / lãnh đạo",
        CourseType.Language => "Ngoại ngữ",
        CourseType.It => "Tin học",
        CourseType.SoftSkill => "Kỹ năng mềm",
        CourseType.PoliticalTheory => "Lý luận chính trị",
        CourseType.Other => "Khác",
        _ => "Không xác định",
    };

    public static string StatusOf(CourseStatus status) => status switch
    {
        CourseStatus.Registered => "Đã đăng ký",
        CourseStatus.InProgress => "Đang học",
        CourseStatus.Completed => "Hoàn thành",
        CourseStatus.Cancelled => "Đã huỷ",
        _ => "Không xác định",
    };

    public static bool IsValidType(byte value) =>
        Enum.IsDefined(typeof(CourseType), value);

    public static bool IsValidStatus(byte value) =>
        Enum.IsDefined(typeof(CourseStatus), value);
}
