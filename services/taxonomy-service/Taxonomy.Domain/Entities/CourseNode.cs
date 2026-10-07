namespace Taxonomy.Domain.Entities;

public class CourseNode
{
    public long CourseNodeId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public short? CreditCount { get; set; }
    public bool IsActive { get; set; } = true;
    public long? CreatedByStaffId { get; set; }
    public long? UpdatedByStaffId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<CurriculumCourse> CurriculumCourses { get; set; } = new List<CurriculumCourse>();
    public virtual ICollection<CourseNodeTag> CourseNodeTags { get; set; } = new List<CourseNodeTag>();
    public virtual ICollection<CourseNodeFollower> CourseNodeFollowers { get; set; } = new List<CourseNodeFollower>();
}
