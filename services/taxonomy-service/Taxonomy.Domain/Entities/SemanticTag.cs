namespace Taxonomy.Domain.Entities;

public class SemanticTag
{
    public long SemanticTagId { get; set; }
    public string TagName { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long? CreatedByUserId { get; set; }
    public bool IsAiGenerated { get; set; } = false;
    public string Status { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<CourseNodeTag> CourseNodeTags { get; set; } = new List<CourseNodeTag>();
}
