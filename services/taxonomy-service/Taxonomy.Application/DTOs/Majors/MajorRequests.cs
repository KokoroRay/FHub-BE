namespace Taxonomy.Application.DTOs.Majors;

/// <summary>
/// Request payload for creating a new Major.
/// </summary>
public record CreateMajorRequest(
    string MajorCode,
    string MajorName,
    string? Description = null,
    bool IsActive = true
);

/// <summary>
/// Request payload for updating an existing Major.
/// </summary>
public record UpdateMajorRequest(
    string MajorName,
    string? Description = null,
    bool IsActive = true,
    string? VietnameseName = null,
    string? Department = null,
    string? HeadOfDepartment = null,
    int? TotalCreditsRequired = null
);

/// <summary>
/// Request payload for adding a course node to a specific semester in a major's curriculum.
/// </summary>
public record AddCourseToSemesterRequest(
    short SemesterNumber,
    string CourseCode,
    string CourseTitle,
    short Credits = 3,
    List<string>? Prerequisites = null,
    bool IsMandatory = true
);
