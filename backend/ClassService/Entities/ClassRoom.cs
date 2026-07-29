namespace ClassService.Entities;

public class ClassRoom
{
    public int Id { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Department { get; set; }
    public int MaxCapacity { get; set; } = 50;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<ClassEnrollment> Enrollments { get; set; } = [];
}

public class ClassEnrollment
{
    public int Id { get; set; }
    public int ClassRoomId { get; set; }

    /// <summary>Id học viên từ StudentService — tham chiếu logic, không FK SQL.</summary>
    public int StudentId { get; set; }
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;

    public ClassRoom ClassRoom { get; set; } = null!;
}
