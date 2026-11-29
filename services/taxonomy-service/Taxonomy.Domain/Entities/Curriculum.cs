namespace Taxonomy.Domain.Entities;

// Thực thể đại diện cho một khung chương trình đào tạo (Curriculum) thuộc một chuyên ngành
public class Curriculum
{
    public long CurriculumId { get; set; }
    public long SpecializationId { get; set; }
    public string CurriculumCode { get; set; } = string.Empty;
    public string CurriculumName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public short EffectiveFromYear { get; set; }
    public short? EffectiveToYear { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Suy xuất MajorId từ Specialization cha nếu đã nạp, ngược lại dùng giá trị tạm (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public long MajorId
    {
        get => Specialization?.MajorId ?? _majorId;
        set => _majorId = value;
    }
    private long _majorId;

    public virtual Specialization Specialization { get; set; } = null!;
    public virtual ICollection<CurriculumCourse> CurriculumCourses { get; set; } = new List<CurriculumCourse>();
}
