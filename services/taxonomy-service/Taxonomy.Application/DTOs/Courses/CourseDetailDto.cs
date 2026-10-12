namespace Taxonomy.Application.DTOs.Courses;

/// <summary>
/// Detailed DTO for viewing a single course.
/// </summary>
public sealed class CourseDetailDto
{
    public long CourseId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public short? CreditCount { get; init; }
    public bool IsActive { get; init; }
    public long? CreatedByStaffId { get; init; }
    public long? UpdatedByStaffId { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
