using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

/// <summary>
/// Repository contract for GovernanceAction — write-only audit trail.
/// </summary>
public interface IGovernanceActionRepository
{
    Task AddAsync(GovernanceAction action, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
