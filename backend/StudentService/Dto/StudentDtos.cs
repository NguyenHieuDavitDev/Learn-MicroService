namespace StudentService.Dto;

public record StudentDto(
    int Id,
    string StudentCode,
    string FullName,
    string Email,
    string? Phone,
    DateOnly DateOfBirth,
    string? Address,
    int? ClassRoomId,
    string? ClassCode,
    string? ClassName,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record NextStudentCodeDto(string StudentCode);

public record CreateStudentDto(
    string? StudentCode,
    string FullName,
    string Email,
    string? Phone,
    DateOnly DateOfBirth,
    string? Address,
    int? ClassRoomId
);

public record UpdateStudentDto(
    string StudentCode,
    string FullName,
    string Email,
    string? Phone,
    DateOnly DateOfBirth,
    string? Address,
    int? ClassRoomId
);

public record UpdateStudentClassRoomDto(int? ClassRoomId);
