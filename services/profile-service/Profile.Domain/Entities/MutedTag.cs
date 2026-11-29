using System;

namespace Profile.Domain.Entities;

// Entity lưu một SemanticTag mà người dùng đã chặn khỏi feed cá nhân
public class MutedTag
{
    public long MutedTagId { get; set; }
    public long ProfileId { get; set; }
    public long SemanticTagId { get; set; }
    public DateTime MutedAt { get; set; } = DateTime.UtcNow;

    public virtual UserProfile? Profile { get; set; }
}
