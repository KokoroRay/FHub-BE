using System;

namespace Identity.Domain.Entities;

public class UserPolicy
{
    public int UserPolicyId { get; set; }
    public int UserId { get; set; }
    public int PolicyId { get; set; }
    public bool IsGranted { get; set; } = true;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public virtual User? User { get; set; }
    public virtual Policy? Policy { get; set; }
}
