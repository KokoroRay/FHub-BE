using System;

namespace Identity.Domain.Entities;

public class RolePolicy
{
    public int RolePolicyId { get; set; }
    public int PolicyId { get; set; }
    public int RoleId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public virtual Policy? Policy { get; set; }
    public virtual Role? Role { get; set; }
}
