namespace Content.Domain.Entities;

// Thực thể liên kết đa hình giữa các loại nội dung (tài liệu, đánh giá, bài viết, quy trình, câu hỏi) và thẻ ngữ nghĩa
public class ContentTag
{
    public long ContentTagId { get; set; }
    public long? StudyMaterialId { get; set; }
    public long? CourseReviewId { get; set; }
    public long? ArticleId { get; set; }
    public long? WorkflowId { get; set; }
    public long? QuestionId { get; set; }
    public long SemanticTagId { get; set; }
    public long? AssignedByUserId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public virtual StudyMaterial? StudyMaterial { get; set; }
    public virtual CourseReview? CourseReview { get; set; }
    public virtual Article? Article { get; set; }
    public virtual Workflow? Workflow { get; set; }
    public virtual Question? Question { get; set; }
}
