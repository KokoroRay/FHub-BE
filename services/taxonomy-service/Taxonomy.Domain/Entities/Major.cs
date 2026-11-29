namespace Taxonomy.Domain.Entities;

// Thực thể đại diện cho một ngành đào tạo (Major)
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
    public virtual ICollection<Specialization> Specializations { get; set; } = new List<Specialization>();

    // Tổng hợp danh sách chương trình đào tạo từ các chuyên ngành con nếu đã nạp (không ánh xạ DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual ICollection<Curriculum> Curricula
    {
        get => (Specializations != null && Specializations.Any(s => s.Curricula.Any()))
            ? Specializations.SelectMany(s => s.Curricula).ToList()
            : _curricula;
        set => _curricula = value;
    }
    private ICollection<Curriculum> _curricula = new List<Curriculum>();
}
