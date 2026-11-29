namespace Taxonomy.Domain.Entities;

// Thực thể đại diện cho một thẻ ngữ nghĩa (Semantic Tag) dùng để phân loại môn học và nội dung
public class SemanticTag
{
    public long SemanticTagId { get; set; }
    public string TagName { get; set; } = string.Empty;
    // Tên thẻ đã chuẩn hóa (viết thường/không dấu cách thừa) để kiểm tra trùng lặp
    public string NormalizedName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long? CreatedByUserId { get; set; }
    public bool IsAiGenerated { get; set; } = false;
    public string Status { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<CourseTag> CourseTags { get; set; } = new List<CourseTag>();

    // Bí danh tương thích ngược cho danh sách liên kết môn học (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual ICollection<CourseTag> CourseNodeTags => CourseTags;
}
