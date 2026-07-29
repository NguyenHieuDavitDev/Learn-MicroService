namespace TypesService.Entities;

/// <summary>
/// Danh mục loại dữ liệu dùng chung (loại hợp đồng, bảo hiểm, bằng cấp…).
/// </summary>
public class CatalogType
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
