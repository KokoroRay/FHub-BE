using System;

namespace Identity.Domain.Entities;

public class AuthToken
{
    public long AuthTokenId { get; set; }
    public long? UserId { get; set; }
    public long? StaffId { get; set; }
    public string TokenType { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public int AttemptCount { get; set; } = 0;
    public string? RequestedIpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual User? User { get; set; }
    public virtual Staff? Staff { get; set; }

    public bool IsValid() => UsedAt == null && RevokedAt == null && ExpiresAt > DateTime.UtcNow;

    public void MarkUsed()
    {
        UsedAt = DateTime.UtcNow;
    }

    public void Revoke()
    {
        RevokedAt = DateTime.UtcNow;
    }
}
