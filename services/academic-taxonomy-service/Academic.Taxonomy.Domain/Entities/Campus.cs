namespace Academic.Taxonomy.Domain.Entities;

/// <summary>
/// Đại diện cho một Cơ sở (Campus) trong hệ thống học thuật.
/// Ánh xạ tới bảng Academic_Campus trong PostgreSQL.
/// </summary>
public class Campus
{
    /// <summary>Khóa chính, tự động tăng.</summary>
    public int CampusId { get; set; }

    /// <summary>Mã định danh ngắn của Campus. Bắt buộc, tối đa 20 ký tự, phải duy nhất.</summary>
    public string CampusCode { get; set; } = string.Empty;

    /// <summary>Tên đầy đủ của Campus. Bắt buộc, tối đa 150 ký tự.</summary>
    public string CampusName { get; set; } = string.Empty;

    /// <summary>Địa chỉ vật lý của Campus. Không bắt buộc, tối đa 300 ký tự.</summary>
    public string? Address { get; set; }

    /// <summary>Trạng thái hoạt động của Campus. True = đang hoạt động, False = đã vô hiệu hóa.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Thời điểm Campus được tạo (UTC). Được đặt tự động khi tạo mới.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Thời điểm cập nhật gần nhất (UTC). Null nếu chưa từng được cập nhật.</summary>
    public DateTime? UpdatedAt { get; set; }
}
