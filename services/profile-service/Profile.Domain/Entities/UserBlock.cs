using System;

namespace Profile.Domain.Entities;

public class UserBlock
{
    public int UserBlockId { get; set; }
    public int UserProfileId { get; set; }
    public int BlockedUserId { get; set; }
    public DateTime BlockedAt { get; set; } = DateTime.UtcNow;

    public virtual UserProfile? UserProfile { get; set; }
}
