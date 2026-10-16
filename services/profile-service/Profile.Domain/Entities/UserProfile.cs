using System;
using System.Collections.Generic;

namespace Profile.Domain.Entities;

public class UserProfile
{
    public long ProfileId { get; set; }
    public long UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public string? AvatarUrl { get; set; }
    public long? CampusId { get; set; }
    public long? MajorId { get; set; }
    public long? SpecializationId { get; set; }
    public short? CurrentSemester { get; set; }
    public short? GraduationYear { get; set; }
    public string ProfileVisibility { get; set; } = "PUBLIC";
    public bool ShowVoteHistory { get; set; } = true;
    public bool ShowContributionHistory { get; set; } = true;
    public bool AllowSearchEngineIndexing { get; set; } = false;
    public string? FeedPreferenceJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<MutedTag> MutedTags { get; set; } = new List<MutedTag>();
    public virtual ICollection<ProfileLink> ProfileLinks { get; set; } = new List<ProfileLink>();
    public virtual ICollection<DataExportRequest> DataExportRequests { get; set; } = new List<DataExportRequest>();
}
