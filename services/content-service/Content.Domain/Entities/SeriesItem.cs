namespace Content.Domain.Entities;

// Thực thể một mục nội dung nằm trong Series kèm vị trí sắp xếp (Position)
public class SeriesItem
{
    public long SeriesItemId { get; set; }
    public long? WorkflowId { get; set; }
    public long? ArticleId { get; set; }
    public long? QuestionId { get; set; }
    public long SeriesId { get; set; }
    public int Position { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;

    public virtual Series Series { get; set; } = null!;
    public virtual Article? Article { get; set; }
    public virtual Workflow? Workflow { get; set; }
    public virtual Question? Question { get; set; }
}
