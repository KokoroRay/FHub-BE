using System;
using System.Collections.Generic;

namespace Identity.Domain.Entities;

// Entity lưu thông tin thiết bị đăng nhập của người dùng hoặc nhân sự (hỗ trợ thiết bị tin cậy 2FA)
public class AccountDevice
{
    public long DeviceId { get; set; }
    public long? UserId { get; set; }
    public long? StaffId { get; set; }
    public string DeviceFingerprint { get; set; } = string.Empty;
    public string? DeviceName { get; set; }
    public string? DeviceType { get; set; }
    public string? OperatingSystem { get; set; }
    public string? Browser { get; set; }
    public bool IsTrusted { get; set; } = false;
    public DateTime FirstSeenAt { get; set; } = DateTime.UtcNow;
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }

    public virtual User? User { get; set; }
    public virtual Staff? Staff { get; set; }
    public virtual ICollection<AccountSession> AccountSessions { get; set; } = new List<AccountSession>();

    // Cập nhật mốc thời gian hoạt động gần nhất và thông tin nhận diện thiết bị nếu có
    public void Touch(string? deviceName = null, string? deviceType = null, string? os = null, string? browser = null)
    {
        LastSeenAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(deviceName)) DeviceName = deviceName;
        if (!string.IsNullOrWhiteSpace(deviceType)) DeviceType = deviceType;
        if (!string.IsNullOrWhiteSpace(os)) OperatingSystem = os;
        if (!string.IsNullOrWhiteSpace(browser)) Browser = browser;
    }
}
