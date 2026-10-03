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

/// <summary>
/// Request payload for creating a new user by Admin.
/// </summary>
public record CreateUserRequest(
    string Email,
    string? FullName = null,
    string? StudentId = null,
    string? StudentCode = null,
    string? Role = null,
    string? Campus = null,
    string? Major = null,
    string? Password = null
);

/// <summary>
/// Result DTO returned after creating a new user.
/// </summary>
public class CreateUserResultDto
{
    public long UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? StudentCode { get; set; }
    public string Role { get; set; } = "STUDENT";
    public string AccountStatus { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Summary DTO for listing users with enriched role and profile details.
/// </summary>
public class UserSummaryDto
{
    public long UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? StudentCode { get; set; }
    public string Role { get; set; } = "Student";
    public List<string> Roles { get; set; } = new();
    public string Campus { get; set; } = "HL";
    public string Major { get; set; } = "Software Engineering";
    public string AccountStatus { get; set; } = "ACTIVE";
    public string VerificationStatus { get; set; } = "VERIFIED";
    public bool IsActive { get; set; } = true;
    public int Karma { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}
