namespace Content.Domain.Entities;

public class Workflow
{
    public long WorkflowId { get; set; }
    public long AuthorUserId { get; set; }
    public long? CourseId { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long? CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public bool IsPinned { get; set; } = false;
    public bool AreCommentsLocked { get; set; } = false;
    public string Status { get; set; } = "DRAFT";
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<WorkflowStep> WorkflowSteps { get; set; } = new List<WorkflowStep>();
    public virtual ICollection<SeriesItem> SeriesItems { get; set; } = new List<SeriesItem>();
    public virtual ICollection<ContentTag> ContentTags { get; set; } = new List<ContentTag>();
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
