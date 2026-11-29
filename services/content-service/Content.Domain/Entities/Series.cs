namespace Content.Domain.Entities;

// Thực thể chuỗi nội dung (Series) gom nhóm các bài viết, quy trình hoặc câu hỏi theo thứ tự
public class Series
{
    public long SeriesId { get; set; }
    public long AuthorUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CoverImageUrl { get; set; }
    public string Status { get; set; } = "DRAFT";
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<SeriesItem> SeriesItems { get; set; } = new List<SeriesItem>();
}
