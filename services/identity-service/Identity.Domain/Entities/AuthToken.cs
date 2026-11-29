using System;

namespace Identity.Domain.Entities;

// Entity lưu các token xác thực dùng một lần (2FA challenge, đặt lại mật khẩu) dạng đã băm
public class AuthToken
{
    public long AuthTokenId { get; set; }
    public long? UserId { get; set; }
    public long? StaffId { get; set; }
    public string TokenType { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public int AttemptCount { get; set; } = 0;
    public string? RequestedIpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual User? User { get; set; }
    public virtual Staff? Staff { get; set; }

    // Kiểm tra token còn hợp lệ (chưa dùng, chưa bị thu hồi và chưa hết hạn)
    public bool IsValid() => UsedAt == null && RevokedAt == null && ExpiresAt > DateTime.UtcNow;

    // Đánh dấu token đã được sử dụng
    public void MarkUsed()
    {
        UsedAt = DateTime.UtcNow;
    }

    // Thu hồi token trước khi hết hạn
    public void Revoke()
    {
        RevokedAt = DateTime.UtcNow;
    }
}
