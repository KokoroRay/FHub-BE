using System;

namespace Governance.Application.DTOs.Verifications;

public class VerificationFilterQuery
{
    public string? Status { get; set; } // Pending, Approved, Rejected
    public string? TargetRole { get; set; }
    public string? Keyword { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class VerificationRequestDto
{
    public int VerificationRequestId { get; set; }
    public int UserId { get; set; }
    public string TargetRole { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PersonalEmail { get; set; }
    public string? StudentCode { get; set; }
    public string EvidenceUrl { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string Status { get; set; } = "Pending";
    public int? ReviewedByStaffId { get; set; }
    public string? ReviewerNotes { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ProcessVerificationRequest
{
    public string Action { get; set; } = "Approve"; // Approve or Reject
    public string? ReviewerNotes { get; set; }
}
