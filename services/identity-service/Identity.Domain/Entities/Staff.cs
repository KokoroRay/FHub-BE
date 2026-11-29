using System;
using System.Collections.Generic;

namespace Identity.Domain.Entities;

// Entity đại diện cho tài khoản nhân sự vận hành (Admin, SchoolRepresentative, CommunityModerator, Staff)
public class Staff
{
    public long StaffId { get; set; }
    public long RoleId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public string? StaffCode { get; set; }
    public DateTime? EmailVerifiedAt { get; set; }
    public string VerificationStatus { get; set; } = "UNVERIFIED";
    public string? VerificationMethod { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public bool TwoFactorEnabled { get; set; } = false;
    public string? TwoFactorMethod { get; set; }
    public string? TwoFactorSecretEncrypted { get; set; }
    public int FailedLoginCount { get; set; } = 0;
    public DateTime? LockedUntil { get; set; }
    public string AccountStatus { get; set; } = "ACTIVE";
    public int TokenVersion { get; set; } = 0;
    public DateTime? PasswordChangedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual Role? Role { get; set; }
    public virtual ICollection<ExternalLogin> ExternalLogins { get; set; } = new List<ExternalLogin>();
    public virtual ICollection<AccountDevice> AccountDevices { get; set; } = new List<AccountDevice>();
    public virtual ICollection<AccountSession> AccountSessions { get; set; } = new List<AccountSession>();
    public virtual ICollection<AuthToken> AuthTokens { get; set; } = new List<AuthToken>();
    public virtual ICollection<LoginAttempt> LoginAttempts { get; set; } = new List<LoginAttempt>();
    public virtual ICollection<AccountStatusHistory> AccountStatusHistories { get; set; } = new List<AccountStatusHistory>();

    // Kiểm tra tài khoản nhân sự có đang bị khóa tạm thời do đăng nhập sai nhiều lần không
    public bool IsLockedOut() => LockedUntil.HasValue && LockedUntil.Value > DateTime.UtcNow;

    // Ghi nhận một lần đăng nhập thất bại và khóa tạm thời nếu vượt ngưỡng cho phép
    public void RecordFailedLogin(int maxFailedAttempts = 5, int lockoutMinutes = 15)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= maxFailedAttempts)
        {
            LockedUntil = DateTime.UtcNow.AddMinutes(lockoutMinutes);
        }
        UpdatedAt = DateTime.UtcNow;
    }

    // Đặt lại bộ đếm đăng nhập sai và gỡ khóa tạm thời sau khi đăng nhập thành công
    public void ResetFailedLogin()
    {
        FailedLoginCount = 0;
        LockedUntil = null;
        UpdatedAt = DateTime.UtcNow;
    }

    // Kiểm tra tài khoản nhân sự đang hoạt động và chưa bị xóa mềm
    public bool IsActive() => AccountStatus == Constants.AccountStatusConstants.Active && DeletedAt == null;
}
