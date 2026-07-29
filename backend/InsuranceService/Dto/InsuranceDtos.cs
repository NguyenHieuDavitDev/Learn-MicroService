using InsuranceService.Entities;

namespace InsuranceService.Dto;

public record InsuranceInfoDto(
    Guid Id,
    Guid StaffId,
    string? StaffFullName,
    string InsuranceNumber,
    byte InsuranceType,
    string InsuranceTypeLabel,
    string Provider,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal SalaryBase,
    byte Status,
    string StatusLabel,
    int? DaysUntilEnd,
    bool IsExpiringSoon,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record CreateInsuranceInfoDto(
    Guid StaffId,
    string InsuranceNumber,
    byte InsuranceType,
    string? Provider,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal SalaryBase,
    byte Status);

public record UpdateInsuranceInfoDto(
    Guid StaffId,
    string InsuranceNumber,
    byte InsuranceType,
    string? Provider,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal SalaryBase,
    byte Status);

public static class InsuranceLabels
{
    public static string TypeOf(InsuranceType type) => type switch
    {
        InsuranceType.Bhxh => "BHXH",
        InsuranceType.Bhyt => "BHYT",
        InsuranceType.Occupational => "Bảo hiểm nghề nghiệp",
        _ => "Không xác định",
    };

    public static string StatusOf(InsuranceStatus status) => status switch
    {
        InsuranceStatus.Draft => "Nháp",
        InsuranceStatus.Active => "Đang hiệu lực",
        InsuranceStatus.Expired => "Hết hạn",
        InsuranceStatus.Cancelled => "Đã hủy",
        _ => "Không xác định",
    };

    public static bool IsValidType(byte value) =>
        Enum.IsDefined(typeof(InsuranceType), value);

    public static bool IsValidStatus(byte value) =>
        Enum.IsDefined(typeof(InsuranceStatus), value);
}
