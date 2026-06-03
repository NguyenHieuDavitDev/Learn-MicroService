namespace ClassService.DTOs;

public record ClassRoomDto(
    int Id,
    string ClassCode,
    string Name,
    string? Description,
    string? Department,
    int MaxCapacity,
    int StudentCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record ClassRoomDetailDto(
    int Id,
    string ClassCode,
    string Name,
    string? Description,
    string? Department,
    int MaxCapacity,
    int StudentCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IEnumerable<ClassStudentDto> Students
);

public record ClassStudentDto(
    int StudentId,
    string StudentCode,
    string FullName,
    string Email,
    string? Phone,
    DateTime EnrolledAt
);

public record CreateClassRoomDto(
    string ClassCode,
    string Name,
    string? Description,
    string? Department,
    int MaxCapacity
);

public record UpdateClassRoomDto(
    string ClassCode,
    string Name,
    string? Description,
    string? Department,
    int MaxCapacity
);

public record EnrollStudentsDto(IEnumerable<int> StudentIds);
