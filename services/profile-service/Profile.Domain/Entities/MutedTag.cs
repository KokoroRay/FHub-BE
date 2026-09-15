using System;

namespace Profile.Domain.Entities;

public class MutedTag
{
    public int MutedTagId { get; set; }
    public int UserProfileId { get; set; }
    public int TagId { get; set; }
    public DateTime MutedAt { get; set; } = DateTime.UtcNow;

    public virtual UserProfile? UserProfile { get; set; }
    public virtual ProfileTag? Tag { get; set; }
}
