using System;

namespace Profile.Domain.Entities;

public class UserBlock
{
    public int UserBlockId { get; set; }
    public int BlockerProfileId { get; set; }
    public int BlockedProfileId { get; set; }
    public DateTime BlockedAt { get; set; } = DateTime.UtcNow;

    public virtual UserProfile? BlockerProfile { get; set; }
    public virtual UserProfile? BlockedProfile { get; set; }
}
