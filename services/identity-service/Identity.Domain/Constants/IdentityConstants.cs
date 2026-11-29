namespace Identity.Domain.Constants;

// Các hằng số trạng thái tài khoản và quy tắc chuyển đổi trạng thái hợp lệ
public static class AccountStatusConstants
{
    public const string Pending = "PENDING";
    public const string Active = "ACTIVE";
    public const string Suspended = "SUSPENDED";
    public const string Locked = "LOCKED";
    public const string Deleted = "DELETED";

    public static readonly IReadOnlyList<string> All =
        new[] { Pending, Active, Suspended, Locked, Deleted };

    // Kiểm tra xem Admin có được phép chuyển trạng thái từ current sang next hay không
    public static bool IsValidTransition(string current, string next)
    {
        // Không cho phép chuyển từ DELETED sang trạng thái khác (trường hợp trùng DELETED được xử lý idempotent ở handler)
        if (current.Equals(Deleted, StringComparison.OrdinalIgnoreCase)) return false;
        return All.Any(s => s.Equals(next, StringComparison.OrdinalIgnoreCase));
    }
}

// Các hằng số trạng thái xác minh tài khoản
public static class VerificationStatusConstants
{
    public const string Unverified = "UNVERIFIED";
    public const string Verified = "VERIFIED";
}

// Các hằng số nguồn phát sinh thay đổi trạng thái tài khoản
public static class ChangeSourceConstants
{
    public const string AdminAction = "ADMIN_ACTION";
    public const string System = "SYSTEM";
    public const string UserRequest = "USER_REQUEST";
    public const string GovernanceAction = "GOVERNANCE_ACTION";
}

// Các hằng số vai trò hệ thống, chuẩn hóa tên vai trò và logic kế thừa quyền
public static class RoleConstants
{
    public const string Admin = "Admin";
    public const string Student = "Student";
    public const string Alumni = "Alumni";
    public const string SchoolRepresentative = "SchoolRepresentative";
    public const string CommunityModerator = "CommunityModerator";
    public const string Staff = "Staff";
    public const string Guest = "Guest";

    public static readonly IReadOnlyList<string> All = new[]
    {
        Admin, Student, Alumni, SchoolRepresentative, CommunityModerator, Staff, Guest
    };

    public static readonly IReadOnlyList<string> StaffRoles = new[]
    {
        SchoolRepresentative, CommunityModerator, Admin, Staff
    };

    // Kiểm tra vai trò có thuộc nhóm nhân sự vận hành hay không
    public static bool IsStaffRole(string? role)
    {
        var normalized = NormalizeRole(role);
        return normalized != null && StaffRoles.Contains(normalized, StringComparer.OrdinalIgnoreCase);
    }

    // Chuẩn hóa bí danh vai trò (ví dụ moderator -> CommunityModerator, schoolrep -> SchoolRepresentative)
    public static string? NormalizeRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return null;
        var trimmed = role.Trim();
        if (trimmed.Equals("moderator", StringComparison.OrdinalIgnoreCase)) return CommunityModerator;
        if (trimmed.Equals("schoolrep", StringComparison.OrdinalIgnoreCase)) return SchoolRepresentative;
        return All.FirstOrDefault(r => r.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
    }

    // Suy diễn danh sách vai trò hiệu lực theo quy tắc kế thừa (Alumni, SchoolRepresentative, CommunityModerator kế thừa quyền Student)
    public static HashSet<string> ResolveEffectiveRoles(IEnumerable<string>? directRoles)
    {
        var effective = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (directRoles == null) return effective;

        foreach (var role in directRoles)
        {
            if (string.IsNullOrWhiteSpace(role)) continue;
            effective.Add(role);

            // Tự động bổ sung quyền Student cho các vai trò kế thừa từ Student
            if (role.Equals(Alumni, StringComparison.OrdinalIgnoreCase) ||
                role.Equals(SchoolRepresentative, StringComparison.OrdinalIgnoreCase) ||
                role.Equals(CommunityModerator, StringComparison.OrdinalIgnoreCase))
            {
                effective.Add(Student);
            }
        }
        return effective;
    }
}

// Các loại token xác thực ngắn hạn (2FA challenge, đặt lại mật khẩu)
public static class AuthTokenTypes
{
    public const string TwoFactorChallenge = "TWO_FACTOR_CHALLENGE";
    public const string PasswordReset = "PASSWORD_RESET";
}

// Các phương thức đăng nhập được ghi nhận trong lịch sử đăng nhập
public static class LoginMethods
{
    public const string LegacyEmail = "LEGACY_EMAIL";
    public const string GoogleSso = "GOOGLE_SSO";
    public const string TwoFactor = "TWO_FACTOR";
}

// Các phương thức xác thực 2 yếu tố (2FA) được hỗ trợ
public static class TwoFactorMethods
{
    public const string Totp = "TOTP";
    public const string EmailOtp = "EMAIL_OTP";
}

// Các lý do thu hồi phiên đăng nhập (session)
public static class RevokeReasons
{
    public const string UserLogout = "USER_LOGOUT";
    public const string AdminRevoked = "ADMIN_REVOKED";
    public const string PasswordReset = "PASSWORD_RESET";
    public const string LogoutAllDevices = "LOGOUT_ALL_DEVICES";
    public const string SessionExpired = "SESSION_EXPIRED";
    public const string TokenReplaced = "TOKEN_REPLACED";
}
