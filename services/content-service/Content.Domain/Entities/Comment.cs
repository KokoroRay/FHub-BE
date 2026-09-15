using System;

namespace Content.Domain.Entities;

public class Comment
{
    public int CommentId { get; set; }
    public int? QuestionId { get; set; }
    public int? AnswerId { get; set; }
    public int AuthorId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual Question? Question { get; set; }
    public virtual Answer? Answer { get; set; }
}
