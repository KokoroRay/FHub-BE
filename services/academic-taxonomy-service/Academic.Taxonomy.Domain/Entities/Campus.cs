using System;
using System.Collections.Generic;

namespace Academic.Taxonomy.Domain.Entities;

/// <summary>
/// Đại diện cho một Cơ sở (Campus) trong hệ thống học thuật.
/// Ánh xạ tới bảng Academic_Campus trong PostgreSQL.
/// </summary>
public class Campus
{
    /// <summary>Khóa chính, tự động tăng.</summary>
    public int CampusId { get; set; }
    public string CampusCode { get; set; } = string.Empty;
    public string CampusName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<CampusMajor> CampusMajors { get; set; } = new List<CampusMajor>();
}
