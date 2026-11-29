namespace Taxonomy.Domain.Entities;

// Thực thể bảng nối gắn thẻ ngữ nghĩa (SemanticTag) cho một môn học (Course)
public class CourseTag
{
    public long CourseTagId { get; set; }
    public long SemanticTagId { get; set; }
    public long CourseId { get; set; }
    public long? AssignedByUserId { get; set; }
    // Nguồn gắn thẻ (ví dụ: USER hoặc AI)
    public string AssignmentSource { get; set; } = "USER";
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    // Thuộc tính tương thích ngược với tên gọi cũ CourseNodeTagId (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeTagId
    {
        get => CourseTagId;
        set => CourseTagId = value;
    }

    // Thuộc tính tương thích ngược với tên gọi cũ CourseNodeId (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }

    public virtual Course Course { get; set; } = null!;
    public virtual SemanticTag SemanticTag { get; set; } = null!;

    // Bí danh tương thích ngược trỏ tới thực thể Course (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual Course CourseNode
    {
        get => Course;
        set => Course = value;
    }
}
