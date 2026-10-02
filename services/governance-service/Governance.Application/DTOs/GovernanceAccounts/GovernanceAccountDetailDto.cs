namespace Governance.Application.DTOs.GovernanceAccounts;

/// <summary>
/// Summary DTO for a governance action taken against an account.
/// </summary>
public sealed class GovernanceActionSummaryDto
{
    public long GovernanceActionId { get; init; }
    public string ActionType { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public long PerformedByAccountId { get; init; }
    public DateTime StartsAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public DateTime? RevertedAt { get; init; }
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Summary DTO for manual verification requests linked to a governance account.
/// </summary>
public sealed class VerificationRequestSummaryDto
{
    public long ManualVerificationRequestId { get; init; }
    public string VerificationType { get; init; } = string.Empty;
    public string? StudentCode { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime SubmittedAt { get; init; }
    public DateTime? ReviewedAt { get; init; }
}

/// <summary>
/// Detailed DTO for a single governance account — used in GET /api/governance-accounts/{id}.
/// </summary>
public sealed class GovernanceAccountDetailDto
{
    public long GovernanceAccountId { get; init; }
    public long UserId { get; init; }
    public string GovernanceRole { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    /// <summary>Governance actions targeting this account (punishments, wipes, etc.).</summary>
    public IReadOnlyList<GovernanceActionSummaryDto> ActionHistory { get; init; } = [];

    /// <summary>Verification requests submitted by this account.</summary>
    public IReadOnlyList<VerificationRequestSummaryDto> VerificationRequests { get; init; } = [];
}
