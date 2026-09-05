using System;

namespace Identity.Application.DTOs;

public class PolicyDto
{
    public int PolicyId { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int AttachedRolesCount { get; set; }
    public int AttachedUsersCount { get; set; }
}

public class CreatePolicyRequest
{
    public string PolicyName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class PolicyFilterQuery
{
    public string? Keyword { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
