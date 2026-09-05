using System;
using System.Collections.Generic;

namespace Identity.Domain.Entities;

public class User
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public string? GoogleId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public bool EmailVerified { get; set; } = false;
    public string Status { get; set; } = "Active";
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public virtual Role? Role { get; set; }
    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public virtual ICollection<UserPolicy> UserPolicies { get; set; } = new List<UserPolicy>();
}

