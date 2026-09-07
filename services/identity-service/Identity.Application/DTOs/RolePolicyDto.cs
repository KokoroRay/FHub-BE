using System;

namespace Identity.Application.DTOs;

public class AttachPolicyToRoleRequest
{
    public int PolicyId { get; set; }
}

public class RolePolicyDto
{
    public int RolePolicyId { get; set; }
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public int PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string? PolicyDescription { get; set; }
    public DateTime AssignedAt { get; set; }
}
