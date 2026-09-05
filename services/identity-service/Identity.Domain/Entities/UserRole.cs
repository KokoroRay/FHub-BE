using System;

namespace Identity.Domain.Entities;

public class UserRole
{
    public int UserRoleId { get; set; }
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    public virtual User? User { get; set; }
    public virtual Role? Role { get; set; }
}
