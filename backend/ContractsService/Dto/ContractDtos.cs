using ContractsService.Entities;

namespace ContractsService.Dto;

public record ContractDto(
    Guid Id,
    string ContractCode,
    Guid? UserId,
    string? UserFullName,
    Guid TypeItemId,
    string? TypeItemName,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal Salary,
    decimal Allowance,
    int WorkingHours,
    byte Status,
    string StatusLabel,
    DateOnly? SignedDate,
    string Notes,
    int? DaysUntilEnd,
    bool IsExpiringSoon,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record CreateContractDto(
    string ContractCode,
    Guid? UserId,
    Guid TypeItemId,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal Salary,
    decimal Allowance,
    int WorkingHours,
    byte Status,
    DateOnly? SignedDate,
    string? Notes);

public record UpdateContractDto(
    string ContractCode,
    Guid? UserId,
    Guid TypeItemId,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal Salary,
    decimal Allowance,
    int WorkingHours,
    byte Status,
    DateOnly? SignedDate,
    string? Notes);

public record AssignContractDto(Guid? UserId);

public static class ContractStatusLabels
{
    public static string Of(ContractStatus status) => status switch
    {
        ContractStatus.Draft => "Nháp",
        ContractStatus.Active => "Đang hiệu lực",
        ContractStatus.Expired => "Hết hạn",
        ContractStatus.Terminated => "Chấm dứt",
        _ => "Không xác định",
    };

    public static bool IsValid(byte status) =>
        Enum.IsDefined(typeof(ContractStatus), status);
}
