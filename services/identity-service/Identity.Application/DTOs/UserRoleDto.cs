using System;

namespace Identity.Application.DTOs;

public class AttachRoleToUserRequest
{
    public int RoleId { get; set; }
}

public class UserRoleDto
{
    public int UserRoleId { get; set; }
    public int UserId { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string? RoleDescription { get; set; }
    public DateTime AssignedAt { get; set; }
}
