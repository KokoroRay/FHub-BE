using System;
using System.Collections.Generic;

namespace Identity.Domain.Entities;

// Entity định nghĩa vai trò phân quyền trong hệ thống (Admin, Student, Alumni, Staff, ...)
public class Role
{
    public long RoleId { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystemRole { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<Staff> StaffMembers { get; set; } = new List<Staff>();
}
