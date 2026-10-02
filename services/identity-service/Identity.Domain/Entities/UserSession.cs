using System;

namespace Identity.Domain.Entities;

public class UserSession
{
    public long SessionId { get; set; }
    public long UserId { get; set; }
    public long DeviceId { get; set; }
    public string RefreshTokenHash { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiresAt { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastActiveAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }
    public string? RevokeReason { get; set; }

    public virtual User? User { get; set; }
    public virtual UserDevice? Device { get; set; }

    public bool IsActive() => RevokedAt == null && RefreshTokenExpiresAt > DateTime.UtcNow;

    public void Revoke(string reason)
    {
        RevokedAt = DateTime.UtcNow;
        RevokeReason = reason;
    }
}
