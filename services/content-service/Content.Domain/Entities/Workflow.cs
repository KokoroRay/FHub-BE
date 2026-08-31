using System;

namespace Content.Domain.Entities;

public class Workflow
{
    public int WorkflowId { get; set; }
    public int CourseNodeId { get; set; }
    public int AuthorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual CourseNode? CourseNode { get; set; }
}
