namespace DepartmentsService.Entities;

/// <summary>
/// Phòng ban theo cấu trúc cây (ParentId → phòng cha).
/// </summary>
public class Department
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid? ParentId { get; set; }
    public string? Phone { get; set; }
    public string? Location { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Department? Parent { get; set; }
    public ICollection<Department> Children { get; set; } = new List<Department>();
}
