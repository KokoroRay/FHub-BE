namespace Taxonomy.Application.DTOs.Courses;

/// <summary>
/// Payload for creating a new course.
/// </summary>
public sealed record CreateCourseRequest(
    string CourseCode,
    string CourseName,
    string? Description,
    short? CreditCount
);

/// <summary>
/// Payload for updating an existing course.
/// </summary>
public sealed record UpdateCourseRequest(
    string CourseCode,
    string CourseName,
    string? Description,
    short? CreditCount,
    bool IsActive
);
