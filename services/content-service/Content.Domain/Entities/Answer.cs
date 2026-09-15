using System;
using System.Collections.Generic;

namespace Content.Domain.Entities;

public class Answer
{
    public int AnswerId { get; set; }
    public int QuestionId { get; set; }
    public int AuthorId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsAccepted { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual Question? Question { get; set; }
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
