using System.Collections.Generic;

namespace Identity.Domain.Entities;

public class Role
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }

    public virtual ICollection<RolePolicy> RolePolicies { get; set; } = new List<RolePolicy>();
    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
