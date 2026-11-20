namespace Content.Domain.Entities;

public class StudyMaterialFile
{
    public long StudyMaterialFileId { get; set; }
    public long StudyMaterialId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StorageObjectKey { get; set; } = string.Empty;
    public string? MimeType { get; set; }
    public long FileSizeBytes { get; set; }
    public int DisplayOrder { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual StudyMaterial StudyMaterial { get; set; } = null!;
}
