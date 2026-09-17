using System;

namespace Content.Domain.Entities;

public class StudyMaterial
{
    public int StudyMaterialId { get; set; }
    public int CourseContentId { get; set; }
    public int AuthorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string MaterialType { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual CourseContent? CourseContent { get; set; }
}
