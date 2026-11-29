using System;
using System.Collections.Generic;
using Identity.Application.DTOs.Users;

namespace Identity.Application.DTOs.Staff;

// DTO tóm tắt thông tin nhân sự cho danh sách quản trị (vai trò, phòng ban, cơ sở).
public class StaffSummaryDto
{
    public long StaffId { get; set; }
    public long RoleId { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string StaffCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Campus { get; set; } = "HL";
    public string AccountStatus { get; set; } = "ACTIVE";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}

// DTO chi tiết nhân sự cho màn hình Admin, bao gồm thông tin bảo mật và lịch sử trạng thái.
public class StaffDetailDto : StaffSummaryDto
{
    public DateTime? EmailVerifiedAt { get; set; }
    public string VerificationStatus { get; set; } = "UNVERIFIED";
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

// Payload yêu cầu tạo mới tài khoản nhân sự bởi Admin.
public record CreateStaffRequest(
    string Email,
    string? FullName = null,
    string? StaffCode = null,
    string? Role = null,
    string? RoleCode = null,
    string? Department = null,
    string? Campus = null,
    string? Password = null
);

// DTO kết quả trả về sau khi tạo mới nhân sự.
public class StaffResultDto
{
    public long StaffId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string StaffCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Campus { get; set; } = "HL";
    public string AccountStatus { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Payload yêu cầu cập nhật hồ sơ và vai trò của nhân sự.
public record UpdateStaffRequest(
    string? FullName = null,
    string? Department = null,
    string? Campus = null,
    string? Role = null,
    string? RoleCode = null
);

// Yêu cầu của Admin để cập nhật trạng thái tài khoản nhân sự (PATCH /api/staff/{id}/status).
public record UpdateStaffStatusRequest(
    string NewStatus,
    string Reason
);

// Yêu cầu của Admin để xóa mềm tài khoản nhân sự (DELETE /api/staff/{id}).
public record DeleteStaffRequest(
    string Reason
);
