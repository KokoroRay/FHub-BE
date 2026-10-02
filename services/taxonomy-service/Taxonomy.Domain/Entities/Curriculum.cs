namespace Taxonomy.Domain.Entities;

public class Curriculum
{
    public long CurriculumId { get; set; }
    public long MajorId { get; set; }
    public string CurriculumCode { get; set; } = string.Empty;
    public string CurriculumName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public short EffectiveFromYear { get; set; }
    public short? EffectiveToYear { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual Major Major { get; set; } = null!;
    public virtual ICollection<CurriculumCourse> CurriculumCourses { get; set; } = new List<CurriculumCourse>();
}
