namespace Content.Domain.Entities;

// Thực thể câu hỏi trong mục Hỏi & Đáp (Q&A), hỗ trợ gắn môn học và chọn câu trả lời hay nhất
public class Question
{
    public long QuestionId { get; set; }
    public long AuthorUserId { get; set; }
    public long? CourseId { get; set; }

    // Thuộc tính bí danh tương thích ngược cho CourseId (không ánh xạ cột trong database)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long? CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }
    public long? BestAnswerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsAnonymous { get; set; } = false;
    public bool IsPinned { get; set; } = false;
    public bool AreCommentsLocked { get; set; } = false;
    public string Status { get; set; } = "OPEN";
    public int ViewCount { get; set; } = 0;
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual Answer? BestAnswer { get; set; }
    public virtual ICollection<Answer> Answers { get; set; } = new List<Answer>();
    public virtual ICollection<ContentTag> ContentTags { get; set; } = new List<ContentTag>();
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public virtual ICollection<SeriesItem> SeriesItems { get; set; } = new List<SeriesItem>();
}
