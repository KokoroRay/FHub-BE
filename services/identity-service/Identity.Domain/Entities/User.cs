using System;
using System.Collections.Generic;

namespace Identity.Domain.Entities;

// Entity đại diện cho tài khoản người dùng (sinh viên, cựu sinh viên, khách) trong hệ thống FHub
public class User
{
    public long UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public string? StudentCode { get; set; }
    public DateTime? EmailVerifiedAt { get; set; }
    public string AcademicStatus { get; set; } = "STUDYING";
    public string VerificationStatus { get; set; } = "UNVERIFIED";
    public string? VerificationMethod { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public bool TwoFactorEnabled { get; set; } = false;
    public string? TwoFactorMethod { get; set; }
    public string? TwoFactorSecretEncrypted { get; set; }
    public int FailedLoginCount { get; set; } = 0;
    public DateTime? LockedUntil { get; set; }
    public string AccountStatus { get; set; } = "PENDING";

    // Phân loại sinh viên/cựu sinh viên suy luận lúc runtime (không lưu trực tiếp xuống DB)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string UserType { get; set; } = "STUDENT";
    public int TokenVersion { get; set; } = 0;
    public DateTime? PasswordChangedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<ExternalLogin> ExternalLogins { get; set; } = new List<ExternalLogin>();
    public virtual ICollection<AccountDevice> AccountDevices { get; set; } = new List<AccountDevice>();
    public virtual ICollection<AccountSession> AccountSessions { get; set; } = new List<AccountSession>();
    public virtual ICollection<AuthToken> AuthTokens { get; set; } = new List<AuthToken>();
    public virtual ICollection<LoginAttempt> LoginAttempts { get; set; } = new List<LoginAttempt>();
    public virtual ICollection<AccountStatusHistory> AccountStatusHistories { get; set; } = new List<AccountStatusHistory>();

    // Các thuộc tính alias giữ tương thích ngược với mã nguồn cũ
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual ICollection<AccountDevice> UserDevices => AccountDevices;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual ICollection<AccountSession> UserSessions => AccountSessions;

    // Kiểm tra tài khoản người dùng có đang bị khóa tạm thời không
    public bool IsLockedOut() => LockedUntil.HasValue && LockedUntil.Value > DateTime.UtcNow;

    // Ghi nhận một lần đăng nhập sai và khóa tạm thời nếu vượt quá ngưỡng
    public void RecordFailedLogin(int maxFailedAttempts = 5, int lockoutMinutes = 15)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= maxFailedAttempts)
        {
            LockedUntil = DateTime.UtcNow.AddMinutes(lockoutMinutes);
        }
        UpdatedAt = DateTime.UtcNow;
    }

    // Đặt lại số lần đăng nhập sai và gỡ khóa tạm thời khi đăng nhập thành công
    public void ResetFailedLogin()
    {
        FailedLoginCount = 0;
        LockedUntil = null;
        UpdatedAt = DateTime.UtcNow;
    }

    // Kiểm tra tài khoản đang hoạt động và chưa bị xóa mềm
    public bool IsActive() => AccountStatus == Constants.AccountStatusConstants.Active && DeletedAt == null;

    // Kiểm tra người dùng có phải là sinh viên/người dùng ngoài hệ thống FPT hay không
    public bool IsExternal() =>
        string.Equals(AcademicStatus, "EXTERNAL", StringComparison.OrdinalIgnoreCase);

    // Kiểm tra người dùng có được phân loại là cựu sinh viên (ALUMNI) hay không (ưu tiên cột AcademicStatus đã lưu DB)
    public bool IsAlumni() =>
        string.Equals(UserType, "ALUMNI", StringComparison.OrdinalIgnoreCase)
        || string.Equals(AcademicStatus, "ALUMNI", StringComparison.OrdinalIgnoreCase)
        || string.Equals(AcademicStatus, "GRADUATED", StringComparison.OrdinalIgnoreCase);

    // Suy luận trạng thái cựu sinh viên (ALUMNI) dựa trên AcademicStatus đã duyệt hoặc khóa học trích xuất từ mã sinh viên/email FPT
    public void DetermineAlumniStatus(int graduatedCohortThreshold = 15)
    {
        if (string.Equals(AcademicStatus, "EXTERNAL", StringComparison.OrdinalIgnoreCase))
        {
            UserType = "EXTERNAL";
            return;
        }

        if (string.Equals(AcademicStatus, "ALUMNI", StringComparison.OrdinalIgnoreCase)
            || string.Equals(AcademicStatus, "GRADUATED", StringComparison.OrdinalIgnoreCase))
        {
            UserType = "ALUMNI";
            return;
        }

        var code = StudentCode;
        if (string.IsNullOrWhiteSpace(code) && !string.IsNullOrWhiteSpace(Email))
        {
            var prefix = Email.Split('@')[0];
            code = prefix;
        }

        if (!string.IsNullOrWhiteSpace(code))
        {
            // Khớp định dạng mã sinh viên FPT chuẩn (ví dụ: HE163421, SE140001)
            var match = System.Text.RegularExpressions.Regex.Match(code, @"^[A-Za-z]{2}(\d{2})\d+$");
            if (!match.Success)
            {
                // Dự phòng cho tiền tố email có chứa mã sinh viên (ví dụ: anhntkhe140001)
                match = System.Text.RegularExpressions.Regex.Match(code, @"[A-Za-z]+(1[0-9]|2[0-9])\d{4}");
            }

            if (match.Success && int.TryParse(match.Groups[1].Value, out var cohort))
            {
                if (cohort >= 10 && cohort <= graduatedCohortThreshold)
                {
                    UserType = "ALUMNI";
                    return;
                }
                else
                {
                    UserType = "STUDENT";
                    return;
                }
            }
        }

        UserType = "STUDENT";
    }
}
