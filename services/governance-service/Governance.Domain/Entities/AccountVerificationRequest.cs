using System;

namespace Governance.Domain.Entities;

public class AccountVerificationRequest
{
    public int VerificationRequestId { get; set; }
    public int UserId { get; set; }
    public string TargetRole { get; set; } = "Role_Alumni"; // Role_Alumni, Role_School_Representative, Role_Student
    public string FullName { get; set; } = string.Empty;
    public string? PersonalEmail { get; set; }
    public string? StudentCode { get; set; }
    public string EvidenceUrl { get; set; } = string.Empty; // Document/Image URL (Student Card, Diploma, etc.)
    public string? Notes { get; set; }
    
    // Status: Pending, Approved, Rejected
    public string Status { get; set; } = "Pending";
    
    public int? ReviewedByStaffId { get; set; }
    public string? ReviewerNotes { get; set; }
    public DateTime? ReviewedAt { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
