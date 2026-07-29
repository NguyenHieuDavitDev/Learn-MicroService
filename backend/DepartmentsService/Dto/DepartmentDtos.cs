namespace DepartmentsService.Dto;

public record DepartmentDto(
    Guid Id,
    string Code,
    string Name,
    Guid? ParentId,
    string? ParentName,
    string? Phone,
    string? Location,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    int ChildCount);

public record DepartmentTreeNodeDto(
    Guid Id,
    string Code,
    string Name,
    Guid? ParentId,
    string? Phone,
    string? Location,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    List<DepartmentTreeNodeDto> Children);

public record CreateDepartmentDto(
    string Code,
    string Name,
    Guid? ParentId,
    string? Phone,
    string? Location);

public record UpdateDepartmentDto(
    string? Code,
    string? Name,
    Guid? ParentId = null,
    /// <summary>True = áp dụng ParentId (null = đưa về gốc).</summary>
    bool UpdateParent = false,
    string? Phone = null,
    string? Location = null);
