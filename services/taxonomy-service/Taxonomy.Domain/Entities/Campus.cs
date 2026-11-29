namespace Taxonomy.Domain.Entities;

// Thực thể đại diện cho một cơ sở đào tạo (Campus)
public class Campus
{
    public long CampusId { get; set; }
    public string CampusCode { get; set; } = string.Empty;
    public string CampusName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string City { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public long? CreatedByStaffId { get; set; }
    public long? UpdatedByStaffId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Danh sách liên kết giữa cơ sở đào tạo và các ngành học được giảng dạy
    public virtual ICollection<CampusMajor> CampusMajors { get; set; } = new List<CampusMajor>();
}
