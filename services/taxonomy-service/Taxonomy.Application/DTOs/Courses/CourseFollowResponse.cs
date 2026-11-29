namespace Taxonomy.Application.DTOs.Courses;

// DTO phản hồi kết quả thao tác theo dõi hoặc bỏ theo dõi môn học (UC18.3 / WBS 16.6)
public sealed class CourseFollowResponse
{
    public long CourseId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public long UserId { get; init; }
    public bool IsFollowing { get; init; }
    public int FollowersCount { get; init; }
    public string Message { get; init; } = string.Empty;
}
