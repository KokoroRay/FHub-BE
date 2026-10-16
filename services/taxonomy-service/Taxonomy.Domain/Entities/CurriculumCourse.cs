namespace Taxonomy.Domain.Entities;

public class CurriculumCourse
{
    public long CurriculumCourseId { get; set; }
    public long CourseId { get; set; }
    public long CurriculumId { get; set; }
    public short SemesterNumber { get; set; }
    public bool IsRequired { get; set; } = true;
    public int? DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual Curriculum Curriculum { get; set; } = null!;
    public virtual Course Course { get; set; } = null!;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual Course CourseNode
    {
        get => Course;
        set => Course = value;
    }
}
