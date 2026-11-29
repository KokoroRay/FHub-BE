namespace Content.Domain.Entities;

// Thực thể lưu trữ câu trả lời cho một câu hỏi trong hệ thống Q&A
public class Answer
{
    public long AnswerId { get; set; }
    public long QuestionId { get; set; }
    public long AuthorUserId { get; set; }
    public string Body { get; set; } = string.Empty;
    public bool IsAnonymous { get; set; } = false;
    public bool IsModeratorVerified { get; set; } = false;
    public long? VerifiedByStaffId { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string Status { get; set; } = "PUBLISHED";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual Question Question { get; set; } = null!;
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
