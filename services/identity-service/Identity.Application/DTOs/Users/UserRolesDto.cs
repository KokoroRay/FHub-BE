namespace Identity.Application.DTOs.Users;

// DTO trả về danh sách vai trò gán trực tiếp và vai trò hiệu lực (kế thừa) của người dùng.
public class UserRolesResultDto
{
    public long UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? StudentCode { get; set; }
    public string? AcademicStatus { get; set; }
    public bool IsExternal { get; set; }
    public List<string> DirectRoles { get; set; } = new();
    public List<string> EffectiveRoles { get; set; } = new();
}

// Payload yêu cầu gán vai trò cho người dùng.
public record AssignUserRoleRequest(
    string RoleCode,
    string? StudentCode = null
);

// Payload yêu cầu thu hồi vai trò của người dùng.
public record RevokeUserRoleRequest(
    string RoleCode
);

// Payload yêu cầu tạo mới tài khoản người dùng bởi Admin.
public record CreateUserRequest(
    string Email,
    string? FullName = null,
    string? StudentId = null,
    string? StudentCode = null,
    string? Role = null,
    string? Campus = null,
    string? Major = null,
    string? Password = null
);

// DTO kết quả trả về sau khi tạo mới người dùng.
public class CreateUserResultDto
{
    public long UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? StudentCode { get; set; }
    public string Role { get; set; } = "STUDENT";
    public string AccountStatus { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// DTO tóm tắt thông tin người dùng kèm vai trò và hồ sơ cho danh sách quản trị.
public class UserSummaryDto
{
    public long UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? StudentCode { get; set; }
    public string Role { get; set; } = "Student";
    public List<string> Roles { get; set; } = new();
    public string Campus { get; set; } = "HL";
    public string Major { get; set; } = "Software Engineering";
    public string AccountStatus { get; set; } = "ACTIVE";
    public string VerificationStatus { get; set; } = "UNVERIFIED";
    public string? AcademicStatus { get; set; }
    public bool IsExternal { get; set; }
    public bool IsActive { get; set; } = true;
    public int Karma { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}

// Một bản ghi lịch sử thay đổi trạng thái tài khoản cho màn hình chi tiết Admin.
public class AccountStatusHistoryDto
{
    public long StatusHistoryId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string ChangeSource { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
}

// DTO chi tiết người dùng cho màn hình Admin, kế thừa UserSummaryDto và bổ sung thông tin bảo mật, lịch sử trạng thái.
public class UserDetailDto : UserSummaryDto
{
    public DateTime? EmailVerifiedAt { get; set; }
    public string? VerificationMethod { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public string? TwoFactorMethod { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTime? LockedUntil { get; set; }
    public DateTime? PasswordChangedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Lịch sử thay đổi trạng thái, sắp xếp mới nhất trước.
    public List<AccountStatusHistoryDto> StatusHistory { get; set; } = new();
}

// Yêu cầu của Admin để cập nhật trạng thái tài khoản người dùng (PATCH /api/users/{id}/status).
// NewStatus: ACTIVE | SUSPENDED | LOCKED | PENDING | DELETED; Reason tối thiểu 5 ký tự.
public record UpdateAccountStatusRequest(
    string NewStatus,
    string Reason
);

// Yêu cầu của Admin để xóa mềm tài khoản người dùng (DELETE /api/users/{id}) kèm lý do bắt buộc.
public record DeleteUserAccountRequest(
    string Reason
);
