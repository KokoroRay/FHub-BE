namespace Content.Domain.Entities;

// Thực thể bài viết (bao gồm bài viết thông thường, tin tức, bài viết nghề nghiệp và kiến thức ngành)
public class Article
{
    // Cột hệ thống xmin của PostgreSQL dùng cho kiểm soát đồng thời lạc quan (optimistic concurrency)
    public uint Version { get; set; }
    public long ArticleId { get; set; }
    public long? AuthorUserId { get; set; }
    public long? AuthorStaffId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? CoverImageUrl { get; set; }
    public string ArticleType { get; set; } = "ARTICLE";
    public bool AreCommentsLocked { get; set; } = false;
    public string Status { get; set; } = "DRAFT";
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<SeriesItem> SeriesItems { get; set; } = new List<SeriesItem>();
    public virtual ICollection<ContentTag> ContentTags { get; set; } = new List<ContentTag>();
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
