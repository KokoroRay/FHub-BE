namespace Content.Domain.Entities;

// Thực thể bình luận gắn với quy trình, bài viết, câu hỏi hoặc câu trả lời (hỗ trợ trả lời lồng nhau)
public class Comment
{
    public long CommentId { get; set; }
    public long? WorkflowId { get; set; }
    public long? ArticleId { get; set; }
    public long? AnswerId { get; set; }
    public long? QuestionId { get; set; }
    public long AuthorUserId { get; set; }
    public long? ParentCommentId { get; set; }
    public string Body { get; set; } = string.Empty;
    public bool IsAnonymous { get; set; } = false;
    public string Status { get; set; } = "PUBLISHED";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual Workflow? Workflow { get; set; }
    public virtual Article? Article { get; set; }
    public virtual Answer? Answer { get; set; }
    public virtual Question? Question { get; set; }
    public virtual Comment? ParentComment { get; set; }
    public virtual ICollection<Comment> Replies { get; set; } = new List<Comment>();
}
