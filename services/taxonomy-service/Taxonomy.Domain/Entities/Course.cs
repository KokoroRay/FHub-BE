namespace Taxonomy.Domain.Entities;

public class Course
{
    public long CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public short? CreditCount { get; set; }
    public bool IsActive { get; set; } = true;
    public long? CreatedByStaffId { get; set; }
    public long? UpdatedByStaffId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }

    public virtual ICollection<CurriculumCourse> CurriculumCourses { get; set; } = new List<CurriculumCourse>();
    public virtual ICollection<CourseTag> CourseTags { get; set; } = new List<CourseTag>();
    public virtual ICollection<CourseFollower> CourseFollowers { get; set; } = new List<CourseFollower>();

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual ICollection<CourseTag> CourseNodeTags => CourseTags;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual ICollection<CourseFollower> CourseNodeFollowers => CourseFollowers;
}
