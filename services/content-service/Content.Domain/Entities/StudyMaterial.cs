namespace Content.Domain.Entities;

// Thực thể tài liệu học tập (hỗ trợ tải tệp trực tiếp hoặc gắn liên kết ngoài)
public class StudyMaterial
{
    public long StudyMaterialId { get; set; }
    public long UploaderUserId { get; set; }
    public long? CourseId { get; set; }

    // Thuộc tính bí danh tương thích ngược cho CourseId (không ánh xạ cột trong database)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long? CourseNodeId
    {
        get => CourseId;
        set => CourseId = value;
    }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string MaterialType { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public string? StorageObjectKey { get; set; }
    public string? ExternalUrl { get; set; }
    public string? MimeType { get; set; }
    public long? FileSizeBytes { get; set; }
    public bool IsPinned { get; set; } = false;
    public string Status { get; set; } = "PUBLISHED";
    public int DownloadCount { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<ContentTag> ContentTags { get; set; } = new List<ContentTag>();
    public virtual ICollection<StudyMaterialFile> Files { get; set; } = new List<StudyMaterialFile>();
}
