using System;
using System.Collections.Generic;

namespace Content.Domain.Entities;

public class Question
{
    public int QuestionId { get; set; }
    public int CourseContentId { get; set; }
    public int AuthorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual CourseContent? CourseContent { get; set; }
    public virtual ICollection<Answer> Answers { get; set; } = new List<Answer>();
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
