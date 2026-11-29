using System;

namespace Identity.Domain.Entities;

// Entity quản lý phiên đăng nhập gắn với refresh token đã băm và thiết bị tương ứng
public class AccountSession
{
    public long SessionId { get; set; }
    public long? UserId { get; set; }
    public long? StaffId { get; set; }
    public long? DeviceId { get; set; }
    public string RefreshTokenHash { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiresAt { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastActiveAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }
    public string? RevokeReason { get; set; }

    public virtual User? User { get; set; }
    public virtual Staff? Staff { get; set; }
    public virtual AccountDevice? Device { get; set; }

    // Kiểm tra phiên đăng nhập còn hiệu lực (chưa bị thu hồi và chưa hết hạn)
    public bool IsActive() => RevokedAt == null && RefreshTokenExpiresAt > DateTime.UtcNow;

    // Thu hồi phiên đăng nhập kèm lý do
    public void Revoke(string reason)
    {
        RevokedAt = DateTime.UtcNow;
        RevokeReason = reason;
    }
}
