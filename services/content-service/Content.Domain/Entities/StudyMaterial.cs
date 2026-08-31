using System;

namespace Content.Domain.Entities;

public class StudyMaterial
{
    public int StudyMaterialId { get; set; }
    public int CourseNodeId { get; set; }
    public int AuthorId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual CourseNode? CourseNode { get; set; }
}
