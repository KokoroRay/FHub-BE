namespace Taxonomy.Domain.Entities;

// Thực thể đại diện cho một chuyên ngành đào tạo (Specialization) trực thuộc một ngành học (Major)
public class Specialization
{
    public long SpecializationId { get; set; }
    public long MajorId { get; set; }
    public string SpecializationCode { get; set; } = string.Empty;
    public string SpecializationName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public long? CreatedByStaffId { get; set; }
    public long? UpdatedByStaffId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual Major Major { get; set; } = null!;
    public virtual ICollection<Curriculum> Curricula { get; set; } = new List<Curriculum>();
}
