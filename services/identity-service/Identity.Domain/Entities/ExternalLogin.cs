using System;

namespace Identity.Domain.Entities;

public class ExternalLogin
{
    public long ExternalLoginId { get; set; }
    public long? UserId { get; set; }
    public long? StaffId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string ProviderUserId { get; set; } = string.Empty;
    public string? ProviderEmail { get; set; }
    public DateTime LinkedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    public virtual User? User { get; set; }
    public virtual Staff? Staff { get; set; }
}
