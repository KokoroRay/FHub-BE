using System;

namespace Content.Domain.Entities;

public class CourseEvaluation
{
    public int CourseEvaluationId { get; set; }
    public int CourseNodeId { get; set; }
    public int EvaluatorId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual CourseNode? CourseNode { get; set; }
}
