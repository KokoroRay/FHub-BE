using System;
using System.Collections.Generic;

namespace Governance.Application.DTOs.UserManagement;

public class UserFilterQuery
{
    public string? Keyword { get; set; }
    public int? CampusId { get; set; }
    public int? MajorId { get; set; }
    public string? Status { get; set; } // Active, Muted, Suspended, Deleted, PendingVerification
    public string? RoleName { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class UserAccountListDto
{
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? StudentCode { get; set; }
    public int? CampusId { get; set; }
    public string? CampusName { get; set; }
    public int? MajorId { get; set; }
    public string? MajorName { get; set; }
    public string Status { get; set; } = "Active";
    public int KarmaScore { get; set; }
    public List<string> Roles { get; set; } = new();
    public bool HasActiveSanctions { get; set; }
    public string? ActiveSanctionType { get; set; }
    public DateTime? SanctionEndDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class UserAccountDetailDto
{
    // Identity Information
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? StudentCode { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Bio { get; set; }
    public int? CampusId { get; set; }
    public string? CampusName { get; set; }
    public int? MajorId { get; set; }
    public string? MajorName { get; set; }
    public int? EnrollmentYear { get; set; }
    public int? GraduationYear { get; set; }
    public string Status { get; set; } = "Active";
    public bool EmailVerified { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    // Reputation & Roles
    public int KarmaScore { get; set; }
    public List<string> Roles { get; set; } = new();
    public List<string> Permissions { get; set; } = new();

    // Sanction & Moderation History
    public List<UserSanctionDto> ActiveSanctions { get; set; } = new();
    public List<UserSanctionDto> SanctionHistory { get; set; } = new();
    public int ReportsAgainstUserCount { get; set; }
    public List<ReportSummaryDto> ReportsAgainstUser { get; set; } = new();
    public List<ModerationRecordDto> ModerationRecords { get; set; } = new();
}

public class UserSanctionDto
{
    public int UserSanctionId { get; set; }
    public int UserId { get; set; }
    public int StaffId { get; set; }
    public string SanctionType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public int? DurationDays { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; }
    public int? ReportId { get; set; }
    public DateTime? RevokedAt { get; set; }
    public int? RevokedByStaffId { get; set; }
    public string? RevokeReason { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ApplySanctionRequest
{
    public string SanctionType { get; set; } = string.Empty; // Mute, Suspend, Warn
    public string Reason { get; set; } = string.Empty;
    public int? DurationDays { get; set; } // null means permanent, or e.g. 3, 7, 30
    public int? ReportId { get; set; }
}

public class RevokeSanctionRequest
{
    public string Reason { get; set; } = string.Empty;
}

public class WipeUserDataRequest
{
    public string Reason { get; set; } = string.Empty; // e.g., "GDPR Right to be Forgotten", "Admin request"
    public string AdminPasswordConfirmation { get; set; } = string.Empty;
}

public class WipeUserDataResultDto
{
    public int UserId { get; set; }
    public bool IsWiped { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime WipedAt { get; set; } = DateTime.UtcNow;
}

public class ReportSummaryDto
{
    public int ReportId { get; set; }
    public int ReporterId { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public int ContentId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ModerationRecordDto
{
    public int ModerationRecordId { get; set; }
    public int ReportId { get; set; }
    public int ModeratorId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}
