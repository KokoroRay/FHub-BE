using System;
using System.Collections.Generic;

namespace Identity.Domain.Entities;

public class Policy
{
    public int PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<RolePolicy> RolePolicies { get; set; } = new List<RolePolicy>();
    public virtual ICollection<UserPolicy> UserPolicies { get; set; } = new List<UserPolicy>();
}

