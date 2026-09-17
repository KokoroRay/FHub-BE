namespace Academic.Taxonomy.Application.DTOs;

/// <summary>
/// DTO trả về thông tin Campus trong API responses.
/// Chứa toàn bộ thông tin của Campus bao gồm các trường mới từ DB schema.
/// </summary>
public class CampusDto
{
    /// <summary>Khóa chính của Campus.</summary>
    public int CampusId { get; set; }

    /// <summary>Mã định danh ngắn của Campus (ví dụ: "FPTHCM", "FPTHN").</summary>
    public string CampusCode { get; set; } = string.Empty;

    /// <summary>Tên đầy đủ của Campus.</summary>
    public string CampusName { get; set; } = string.Empty;

    /// <summary>Địa chỉ của Campus. Có thể null.</summary>
    public string? Address { get; set; }

    /// <summary>Trạng thái hoạt động: true = đang hoạt động, false = đã vô hiệu hóa.</summary>
    public bool IsActive { get; set; }

    /// <summary>Thời điểm Campus được tạo (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Thời điểm cập nhật gần nhất. Null nếu chưa được cập nhật.</summary>
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// DTO nhận dữ liệu từ client khi tạo mới Campus (HTTP POST body).
/// </summary>
public class CreateCampusDto
{
    /// <summary>Mã Campus. Bắt buộc, tối đa 20 ký tự, phải duy nhất trong hệ thống.</summary>
    public string CampusCode { get; set; } = string.Empty;

    /// <summary>Tên Campus. Bắt buộc, tối đa 150 ký tự.</summary>
    public string CampusName { get; set; } = string.Empty;

    /// <summary>Địa chỉ Campus. Không bắt buộc, tối đa 300 ký tự.</summary>
    public string? Address { get; set; }
}

/// <summary>
/// DTO nhận dữ liệu từ client khi cập nhật thông tin Campus (HTTP PUT body).
/// </summary>
public class UpdateCampusDto
{
    /// <summary>Mã Campus mới. Bắt buộc, tối đa 20 ký tự, phải duy nhất (nếu thay đổi).</summary>
    public string CampusCode { get; set; } = string.Empty;

    /// <summary>Tên Campus mới. Bắt buộc, tối đa 150 ký tự.</summary>
    public string CampusName { get; set; } = string.Empty;

    /// <summary>Địa chỉ Campus mới. Không bắt buộc.</summary>
    public string? Address { get; set; }

    /// <summary>Trạng thái hoạt động mới. true = kích hoạt, false = vô hiệu hóa.</summary>
    public bool IsActive { get; set; } = true;
}
