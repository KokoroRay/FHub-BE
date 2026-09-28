namespace Taxonomy.Domain.Entities;

public class CourseNodeTag
{
    public long CourseNodeTagId { get; set; }
    public long SemanticTagId { get; set; }
    public long CourseNodeId { get; set; }
    public long? AssignedByUserId { get; set; }
    public string AssignmentSource { get; set; } = "USER";
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public virtual CourseNode CourseNode { get; set; } = null!;
    public virtual SemanticTag SemanticTag { get; set; } = null!;
}
