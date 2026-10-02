namespace Governance.Application.DTOs.GovernanceAccounts;

/// <summary>
/// Request body for applying a governance action (SUSPEND, MUTE, WARN, etc.).
/// </summary>
public sealed class CreateGovernanceActionRequest
{
    /// <summary>Action type: SUSPEND | MUTE | WARN</summary>
    public string ActionType { get; init; } = string.Empty;

    /// <summary>Mandatory business reason for auditing.</summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>Optional expiry — null means permanent (for SUSPEND this is a hard-delete guard).</summary>
    public DateTime? ExpiresAt { get; init; }
}

/// <summary>
/// Response DTO returned after a governance action is recorded.
/// </summary>
public sealed class GovernanceActionDto
{
    public long GovernanceActionId { get; init; }
    public long TargetAccountId { get; init; }
    public string ActionType { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public DateTime StartsAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Request body for wipe-data (permanent account deactivation + audit log).
/// </summary>
public sealed class WipeUserAccountRequest
{
    /// <summary>Mandatory business reason for the wipe action.</summary>
    public string Reason { get; init; } = string.Empty;
}
