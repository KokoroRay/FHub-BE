using System;
using System.Collections.Generic;
using Identity.Application.DTOs.Users;

namespace Identity.Application.DTOs.Staff;

/// <summary>
/// Summary DTO for listing staff members with role, department, and campus details.
/// </summary>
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

/// <summary>
/// Rich staff detail DTO for Admin view — includes security metadata and status history.
/// </summary>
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

    /// <summary>Status change history, newest first.</summary>
    public List<AccountStatusHistoryDto> StatusHistory { get; set; } = new();
}

/// <summary>
/// Request payload for creating a new staff member by Admin.
/// </summary>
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

/// <summary>
/// Result DTO returned after creating a new staff member.
/// </summary>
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

/// <summary>
/// Request payload for updating staff profile and role.
/// </summary>
public record UpdateStaffRequest(
    string? FullName = null,
    string? Department = null,
    string? Campus = null,
    string? Role = null,
    string? RoleCode = null
);

/// <summary>
/// Admin request to update a staff member's account status (PATCH /api/staff/{id}/status).
/// </summary>
public record UpdateStaffStatusRequest(
    string NewStatus,
    string Reason
);

/// <summary>
/// Admin request to soft-delete a staff account (DELETE /api/staff/{id}).
/// </summary>
public record DeleteStaffRequest(
    string Reason
);
