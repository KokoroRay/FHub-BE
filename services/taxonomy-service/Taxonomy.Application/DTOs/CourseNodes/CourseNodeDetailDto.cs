namespace Taxonomy.Application.DTOs.CourseNodes;

/// <summary>
/// Detailed DTO used in single-item (GetById) responses.
/// Includes tag count and curriculum association count for admin overview.
/// </summary>
public sealed class CourseNodeDetailDto
{
    public long CourseNodeId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public short? CreditCount { get; init; }
    public bool IsActive { get; init; }
    public int TagCount { get; init; }
    public int CurriculumCount { get; init; }
    public int FollowerCount { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
