using System.Collections.Generic;

namespace Identity.Application.DTOs;

public class EffectivePolicyDto
{
    public int PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string SourceType { get; set; } = string.Empty; // "Role" or "Inline"
    public string? SourceRoleName { get; set; }
}

public class UserEffectivePermissionsDto
{
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public List<RoleDto> AssignedRoles { get; set; } = new();
    public List<PolicyDto> InlinePolicies { get; set; } = new();
    public List<EffectivePolicyDto> EffectivePolicies { get; set; } = new();
}
