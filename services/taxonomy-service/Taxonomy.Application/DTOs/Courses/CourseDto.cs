namespace Taxonomy.Application.DTOs.Courses;

/// <summary>
/// Summary DTO used in list responses.
/// </summary>
public sealed class CourseDto
{
    public long CourseId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public short? CreditCount { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    public bool IsFollowing { get; init; }
    public int FollowersCount { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
}
