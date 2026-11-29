namespace Taxonomy.Application.DTOs.Courses;

// Payload yêu cầu tạo mới môn học
public sealed record CreateCourseRequest(
    string CourseCode,
    string CourseName,
    string? Description,
    short? CreditCount
);

// Payload yêu cầu cập nhật thông tin môn học hiện có
public sealed record UpdateCourseRequest(
    string CourseCode,
    string CourseName,
    string? Description,
    short? CreditCount,
    bool IsActive
);
