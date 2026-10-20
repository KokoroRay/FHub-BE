namespace Taxonomy.Application.DTOs.Courses;

/// <summary>
/// Response DTO for Course Follow / Unfollow actions (UC18.3 / WBS 16.6).
/// </summary>
public sealed class CourseFollowResponse
{
    public long CourseId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public long UserId { get; init; }
    public bool IsFollowing { get; init; }
    public int FollowersCount { get; init; }
    public string Message { get; init; } = string.Empty;
}
