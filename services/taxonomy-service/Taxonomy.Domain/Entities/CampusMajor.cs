namespace Taxonomy.Domain.Entities;

public class CampusMajor
{
    public long CampusMajorId { get; set; }
    public long MajorId { get; set; }
    public long CampusId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual Campus Campus { get; set; } = null!;
    public virtual Major Major { get; set; } = null!;
}
