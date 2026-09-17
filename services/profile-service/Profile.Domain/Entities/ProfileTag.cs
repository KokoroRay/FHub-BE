using System;
using System.Collections.Generic;

namespace Profile.Domain.Entities;

public class ProfileTag
{
    public int TagId { get; set; }
    public string TagName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<MutedTag> MutedTags { get; set; } = new List<MutedTag>();
}
