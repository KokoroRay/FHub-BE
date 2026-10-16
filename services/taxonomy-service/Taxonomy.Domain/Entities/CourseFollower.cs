namespace Taxonomy.Domain.Entities;

public class CourseFollower
{
    public long CourseFollowerId { get; set; }
    public long CourseId { get; set; }
    public long UserId { get; set; }
    public DateTime FollowedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UnfollowedAt { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeFollowerId
    {
        get => CourseFollowerId;
        set => CourseFollowerId = value;
    }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }

    public virtual Course Course { get; set; } = null!;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual Course CourseNode
    {
        get => Course;
        set => Course = value;
    }
}
