using System;
using System.Collections.Generic;

namespace Governance.Application.DTOs.External;

public class IdentityUserDto
{
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Status { get; set; } = "Active"; // Active, Muted, Suspended, Deleted
    public bool EmailVerified { get; set; }
    public int RoleId { get; set; }
    public string? RoleName { get; set; }
    public List<string> Roles { get; set; } = new();
    public List<string> Permissions { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class UserProfileDto
{
    public int UserProfileId { get; set; }
    public int UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? Bio { get; set; }
    public string? StudentCode { get; set; }
    public int? CampusId { get; set; }
    public string? CampusName { get; set; }
    public int? MajorId { get; set; }
    public string? MajorName { get; set; }
    public int? EnrollmentYear { get; set; }
    public int? GraduationYear { get; set; }
    public int KarmaScore { get; set; }
    public DateTime CreatedAt { get; set; }
}
