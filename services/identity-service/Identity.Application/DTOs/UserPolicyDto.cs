using System;

namespace Identity.Application.DTOs;

public class AttachInlinePolicyToUserRequest
{
    public int PolicyId { get; set; }
}

public class UserPolicyDto
{
    public int UserPolicyId { get; set; }
    public int UserId { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public int PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string? PolicyDescription { get; set; }
    public DateTime AssignedAt { get; set; }
}
