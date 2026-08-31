using System;

namespace Profile.Domain.Entities;

public class UserPreference
{
    public int UserPreferenceId { get; set; }
    public int UserProfileId { get; set; }
    public string Language { get; set; } = "vi";
    public string Theme { get; set; } = "System";
    public string ProfileVisibility { get; set; } = "Public";
    public bool ShowAcademicInformation { get; set; } = true;
    public bool AllowMentorshipRequests { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual UserProfile? UserProfile { get; set; }
}
