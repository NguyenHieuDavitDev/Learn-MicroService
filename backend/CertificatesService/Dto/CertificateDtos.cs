using CertificatesService.Entities;

namespace CertificatesService.Dto;

public record CertificateDto(
    Guid Id,
    Guid StaffId,
    string? StaffFullName,
    string CertificateName,
    string CertificateNumber,
    byte CertificateType,
    string CertificateTypeLabel,
    string IssuedBy,
    DateOnly IssuedDate,
    DateOnly? ExpiryDate,
    string? FileUrl,
    int? DaysUntilExpiry,
    bool IsExpiringSoon,
    bool IsExpired,
    DateTime CreatedAt);

public record CreateCertificateDto(
    Guid StaffId,
    string CertificateName,
    string CertificateNumber,
    byte CertificateType,
    string? IssuedBy,
    DateOnly IssuedDate,
    DateOnly? ExpiryDate,
    string? FileUrl);

public record UpdateCertificateDto(
    Guid StaffId,
    string CertificateName,
    string CertificateNumber,
    byte CertificateType,
    string? IssuedBy,
    DateOnly IssuedDate,
    DateOnly? ExpiryDate,
    string? FileUrl);

public static class CertificateLabels
{
    public static string TypeOf(CertificateType type) => type switch
    {
        CertificateType.Professional => "Chuyên môn / nghề",
        CertificateType.Language => "Ngoại ngữ",
        CertificateType.It => "Tin học",
        CertificateType.SoftSkill => "Kỹ năng mềm",
        CertificateType.Other => "Khác",
        _ => "Không xác định",
    };

    public static bool IsValidType(byte value) =>
        Enum.IsDefined(typeof(CertificateType), value);
}
