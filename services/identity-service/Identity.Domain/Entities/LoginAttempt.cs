using System;

namespace Identity.Domain.Entities;

// Entity ghi nhận từng lần thử đăng nhập (thành công hoặc thất bại) phục vụ giám sát an ninh
public class LoginAttempt
{
    public long LoginAttemptId { get; set; }
    public long? UserId { get; set; }
    public long? StaffId { get; set; }
    public string AttemptedIdentifier { get; set; } = string.Empty;
    public string LoginMethod { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceFingerprint { get; set; }
    public bool IsSuccessful { get; set; }
    public string? FailureReason { get; set; }
    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;

    public virtual User? User { get; set; }
    public virtual Staff? Staff { get; set; }
}
