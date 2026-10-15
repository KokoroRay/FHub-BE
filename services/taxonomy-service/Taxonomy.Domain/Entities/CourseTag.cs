namespace Taxonomy.Domain.Entities;

public class CourseTag
{
    public long CourseTagId { get; set; }
    public long SemanticTagId { get; set; }
    public long CourseId { get; set; }
    public long? AssignedByUserId { get; set; }
    public string AssignmentSource { get; set; } = "USER";
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeTagId
    {
        get => CourseTagId;
        set => CourseTagId = value;
    }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }

    public virtual Course Course { get; set; } = null!;
    public virtual SemanticTag SemanticTag { get; set; } = null!;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual Course CourseNode
    {
        get => Course;
        set => Course = value;
    }
}
