namespace Identity.Application.DTOs.Users;

/// <summary>
/// Result DTO containing the user's direct and effective (inherited) roles.
/// </summary>
public class UserRolesResultDto
{
    public long UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? StudentCode { get; set; }
    public List<string> DirectRoles { get; set; } = new();
    public List<string> EffectiveRoles { get; set; } = new();
}

/// <summary>
/// Request payload for assigning a role to a user.
/// </summary>
public record AssignUserRoleRequest(
    string RoleCode
);

/// <summary>
/// Request payload for revoking a role from a user.
/// </summary>
public record RevokeUserRoleRequest(
    string RoleCode
);
