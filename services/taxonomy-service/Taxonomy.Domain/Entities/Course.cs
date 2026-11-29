namespace Taxonomy.Domain.Entities;

// Thực thể đại diện cho một môn học (Course / CourseNode) trong hệ thống phân loại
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

    // Thuộc tính tương thích ngược với tên gọi cũ CourseNodeId (không ánh xạ xuống DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }

    public virtual ICollection<CurriculumCourse> CurriculumCourses { get; set; } = new List<CurriculumCourse>();
    public virtual ICollection<CourseTag> CourseTags { get; set; } = new List<CourseTag>();
    public virtual ICollection<CourseFollower> CourseFollowers { get; set; } = new List<CourseFollower>();

    // Bí danh tương thích ngược cho danh sách thẻ của môn học (không ánh xạ xuống DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual ICollection<CourseTag> CourseNodeTags => CourseTags;

    // Bí danh tương thích ngược cho danh sách người theo dõi môn học (không ánh xạ xuống DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual ICollection<CourseFollower> CourseNodeFollowers => CourseFollowers;
}
