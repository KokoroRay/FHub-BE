namespace Taxonomy.Domain.Entities;

// Thực thể ánh xạ môn học vào từng học kỳ cụ thể trong một khung chương trình đào tạo
public class CurriculumCourse
{
    public long CurriculumCourseId { get; set; }
    public long CourseId { get; set; }
    public long CurriculumId { get; set; }
    public short SemesterNumber { get; set; }
    public bool IsRequired { get; set; } = true;
    public int? DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Thuộc tính tương thích ngược với tên gọi cũ CourseNodeId (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }

    // Dấu thời gian cập nhật tạm thời trong bộ nhớ (không lưu xuống DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual Curriculum Curriculum { get; set; } = null!;
    public virtual Course Course { get; set; } = null!;

    // Bí danh tương thích ngược trỏ tới thực thể Course (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual Course CourseNode
    {
        get => Course;
        set => Course = value;
    }
}
