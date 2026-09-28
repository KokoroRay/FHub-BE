using System;
using System.Collections.Generic;

namespace Identity.Domain.Entities;

public class UserDevice
{
    public long DeviceId { get; set; }
    public long UserId { get; set; }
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
    public virtual ICollection<UserSession> UserSessions { get; set; } = new List<UserSession>();
}
