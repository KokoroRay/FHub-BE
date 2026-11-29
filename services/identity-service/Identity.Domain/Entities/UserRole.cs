using System;

namespace Identity.Domain.Entities;

// Entity trung gian liên kết người dùng (User) với vai trò (Role) được gán
public class UserRole
{
    public long UserRoleId { get; set; }
    public long RoleId { get; set; }
    public long UserId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }

    public virtual User? User { get; set; }
    public virtual Role? Role { get; set; }
}
