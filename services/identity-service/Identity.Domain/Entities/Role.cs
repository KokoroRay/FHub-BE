using System;
using Identity.Domain.Enums;

namespace Identity.Domain.Entities;

public class Role
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public RoleType RoleType { get; set; } = RoleType.Student;
}
