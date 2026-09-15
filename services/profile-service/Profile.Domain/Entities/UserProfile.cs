using System;
using System.Collections.Generic;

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
    public string PreferredLanguage { get; set; } = "vi";
    public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh";
    public string ProfileVisibility { get; set; } = "Public";
    public bool DiscoverableBySearch { get; set; } = true;
    public bool ShowOnlineStatus { get; set; } = true;
    public bool ShowStudentCode { get; set; } = false;
    public bool ShowCampus { get; set; } = true;
    public bool ShowMajor { get; set; } = true;
    public bool ShowEnrollmentYear { get; set; } = true;
    public bool ShowGraduationYear { get; set; } = true;
    public string WhoCanMessage { get; set; } = "Everyone";
    public string WhoCanSendMentorshipRequest { get; set; } = "Everyone";
    public string WhoCanTagMe { get; set; } = "Everyone";
    public string WhoCanMentionMe { get; set; } = "Everyone";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<UserBlock> BlockedUsers { get; set; } = new List<UserBlock>();
    public virtual ICollection<UserBlock> BlockedByUsers { get; set; } = new List<UserBlock>();
    public virtual ICollection<MentorshipRequest> SentMentorshipRequests { get; set; } = new List<MentorshipRequest>();
    public virtual ICollection<MentorshipRequest> ReceivedMentorshipRequests { get; set; } = new List<MentorshipRequest>();
    public virtual ICollection<MutedTag> MutedTags { get; set; } = new List<MutedTag>();
}
