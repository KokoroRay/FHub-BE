namespace Governance.Application.DTOs.GovernanceAccounts;

/// <summary>
/// Summary DTO for listing governance accounts.
/// </summary>
public sealed class GovernanceAccountDto
{
    public long GovernanceAccountId { get; init; }
    public long UserId { get; init; }
    public string GovernanceRole { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
