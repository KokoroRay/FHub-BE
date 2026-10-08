using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

/// <summary>
/// Repository contract for GovernanceAccount aggregate.
/// </summary>
public interface IGovernanceAccountRepository
{
    Task<GovernanceAccount?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<GovernanceAccount?> GetByStaffIdAsync(long staffId, CancellationToken cancellationToken = default);
    Task<GovernanceAccount?> GetByIdWithDetailsAsync(long id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<GovernanceAccount> Items, int TotalCount)> GetPagedAsync(
        string? governanceRole,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddAsync(GovernanceAccount account, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
