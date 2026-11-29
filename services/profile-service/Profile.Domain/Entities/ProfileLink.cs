using System;

namespace Profile.Domain.Entities;

// Entity lưu một liên kết mạng xã hội hoặc website gắn trên hồ sơ người dùng
public class ProfileLink
{
    public long ProfileLinkId { get; set; }
    public long ProfileId { get; set; }
    public string PlatformName { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int DisplayOrder { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual UserProfile? Profile { get; set; }
}
