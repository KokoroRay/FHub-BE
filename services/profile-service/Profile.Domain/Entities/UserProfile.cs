using System;

namespace Profile.Domain.Entities;

public class UserProfile
{
    public int UserProfileId { get; set; }
    public int UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? Bio { get; set; }
    public string? StudentCode { get; set; }
    public int? CampusId { get; set; }
    public int? MajorId { get; set; }
    public int? EnrollmentYear { get; set; }
    public int? GraduationYear { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual UserPreference? Preference { get; set; }
}
