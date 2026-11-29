using System;
using System.Collections.Generic;

namespace Profile.Domain.Entities;

// Entity chính đại diện cho hồ sơ cá nhân, thông tin học thuật và cài đặt quyền riêng tư của người dùng
public class UserProfile
{
    public long ProfileId { get; set; }
    // Khóa logic liên kết 1-1 với tài khoản bên identity-service
    public long UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public string? AvatarUrl { get; set; }
    public long? CampusId { get; set; }
    public long? MajorId { get; set; }
    public long? SpecializationId { get; set; }
    public short? CurrentSemester { get; set; }
    public short? GraduationYear { get; set; }
    // Chế độ hiển thị hồ sơ: PUBLIC / CONNECTIONS_ONLY / PRIVATE
    public string ProfileVisibility { get; set; } = "PUBLIC";
    public bool ShowVoteHistory { get; set; } = true;
    public bool ShowContributionHistory { get; set; } = true;
    public bool AllowSearchEngineIndexing { get; set; } = false;
    // Chuỗi JSON tự do lưu cấu hình cá nhân hóa feed
    public string? FeedPreferenceJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    // Mốc thời gian xóa mềm (null nếu hồ sơ đang hoạt động)
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<MutedTag> MutedTags { get; set; } = new List<MutedTag>();
    public virtual ICollection<ProfileLink> ProfileLinks { get; set; } = new List<ProfileLink>();
    public virtual ICollection<DataExportRequest> DataExportRequests { get; set; } = new List<DataExportRequest>();
}
