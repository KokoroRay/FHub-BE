namespace Taxonomy.Domain.Entities;

public class Major
{
    public long MajorId { get; set; }
    public string MajorCode { get; set; } = string.Empty;
    public string MajorName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public long? CreatedByStaffId { get; set; }
    public long? UpdatedByStaffId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<CampusMajor> CampusMajors { get; set; } = new List<CampusMajor>();
    public virtual ICollection<Curriculum> Curricula { get; set; } = new List<Curriculum>();
}
