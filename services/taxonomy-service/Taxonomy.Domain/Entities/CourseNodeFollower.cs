namespace Taxonomy.Domain.Entities;

public class CourseNodeFollower
{
    public long CourseNodeFollowerId { get; set; }
    public long CourseNodeId { get; set; }
    public long UserId { get; set; }
    public DateTime FollowedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UnfollowedAt { get; set; }

    public virtual CourseNode CourseNode { get; set; } = null!;
}
