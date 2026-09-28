namespace Taxonomy.Domain.Entities;

public class CurriculumCourse
{
    public long CurriculumCourseId { get; set; }
    public long CourseNodeId { get; set; }
    public long CurriculumId { get; set; }
    public short SemesterNumber { get; set; }
    public bool IsRequired { get; set; } = true;
    public int? DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual Curriculum Curriculum { get; set; } = null!;
    public virtual CourseNode CourseNode { get; set; } = null!;
}
