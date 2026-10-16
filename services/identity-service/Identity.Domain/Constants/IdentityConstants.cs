namespace Identity.Domain.Constants;

public static class AccountStatusConstants
{
    public const string Pending = "PENDING";
    public const string Active = "ACTIVE";
    public const string Suspended = "SUSPENDED";
    public const string Locked = "LOCKED";
    public const string Deleted = "DELETED";

    public static readonly IReadOnlyList<string> All =
        new[] { Pending, Active, Suspended, Locked, Deleted };

    /// <summary>Returns true if transition from <paramref name="current"/> to <paramref name="next"/> is allowed for an Admin.</summary>
    public static bool IsValidTransition(string current, string next)
    {
        // Cannot transition from Deleted to any other status except Deleted itself (idempotent guard handled at handler level)
        if (current.Equals(Deleted, StringComparison.OrdinalIgnoreCase)) return false;
        return All.Any(s => s.Equals(next, StringComparison.OrdinalIgnoreCase));
    }
}

public static class VerificationStatusConstants
{
    public const string Unverified = "UNVERIFIED";
    public const string Verified = "VERIFIED";
}

public static class ChangeSourceConstants
{
    public const string AdminAction = "ADMIN_ACTION";
    public const string System = "SYSTEM";
    public const string UserRequest = "USER_REQUEST";
    public const string GovernanceAction = "GOVERNANCE_ACTION";
}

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

    public static bool IsStaffRole(string? role)
    {
        var normalized = NormalizeRole(role);
        return normalized != null && StaffRoles.Contains(normalized, StringComparer.OrdinalIgnoreCase);
    }

    public static string? NormalizeRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return null;
        var trimmed = role.Trim();
        if (trimmed.Equals("moderator", StringComparison.OrdinalIgnoreCase)) return CommunityModerator;
        if (trimmed.Equals("schoolrep", StringComparison.OrdinalIgnoreCase)) return SchoolRepresentative;
        return All.FirstOrDefault(r => r.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Implements role inheritance:
    /// - Admin is standalone.
    /// - Alumni, SchoolRepresentative, and CommunityModerator all inherit from Student.
    /// - Student has base student privileges.
    /// </summary>
    public static HashSet<string> ResolveEffectiveRoles(IEnumerable<string>? directRoles)
    {
        var effective = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (directRoles == null) return effective;

        foreach (var role in directRoles)
        {
            if (string.IsNullOrWhiteSpace(role)) continue;
            effective.Add(role);

            // Inherit from Student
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

public static class AuthTokenTypes
{
    public const string TwoFactorChallenge = "TWO_FACTOR_CHALLENGE";
    public const string PasswordReset = "PASSWORD_RESET";
}

public static class LoginMethods
{
    public const string LegacyEmail = "LEGACY_EMAIL";
    public const string GoogleSso = "GOOGLE_SSO";
    public const string TwoFactor = "TWO_FACTOR";
}

public static class TwoFactorMethods
{
    public const string Totp = "TOTP";
    public const string EmailOtp = "EMAIL_OTP";
}

public static class RevokeReasons
{
    public const string UserLogout = "USER_LOGOUT";
    public const string AdminRevoked = "ADMIN_REVOKED";
    public const string PasswordReset = "PASSWORD_RESET";
    public const string LogoutAllDevices = "LOGOUT_ALL_DEVICES";
    public const string SessionExpired = "SESSION_EXPIRED";
    public const string TokenReplaced = "TOKEN_REPLACED";
}
