namespace Academic.Taxonomy.Domain.Entities;

public class CourseNode
{
    public int CourseNodeId { get; set; }
    public int TopicId { get; set; }
    public int MajorId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;

    public virtual Topic? Topic { get; set; }
    public virtual Major? Major { get; set; }
}
