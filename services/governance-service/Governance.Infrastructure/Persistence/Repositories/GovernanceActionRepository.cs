using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;

namespace Governance.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of IGovernanceActionRepository.
/// Write-only: GovernanceActions are immutable audit records.
/// </summary>
public sealed class GovernanceActionRepository : IGovernanceActionRepository
{
    private readonly GovernanceDbContext _context;

    public GovernanceActionRepository(GovernanceDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(GovernanceAction action, CancellationToken cancellationToken = default)
        => await _context.GovernanceActions.AddAsync(action, cancellationToken);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);
}
