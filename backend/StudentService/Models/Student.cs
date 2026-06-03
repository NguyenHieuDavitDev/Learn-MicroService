namespace StudentService.Models;

public class Student
{
    public int Id { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public string? Address { get; set; }

    /// <summary>Khóa ngoại logic tới ClassService.ClassRoom (Id).</summary>
    public int? ClassRoomId { get; set; }

    /// <summary>Bản sao denormalized — đọc nhanh, không gọi ClassService.</summary>
    public string? ClassCode { get; set; }
    public string? ClassName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
