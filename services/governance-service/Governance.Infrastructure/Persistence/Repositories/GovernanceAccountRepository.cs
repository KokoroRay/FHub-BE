using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Governance.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of IGovernanceAccountRepository.
/// </summary>
public sealed class GovernanceAccountRepository : IGovernanceAccountRepository
{
    private readonly GovernanceDbContext _context;

    public GovernanceAccountRepository(GovernanceDbContext context)
    {
        _context = context;
    }

    public async Task<GovernanceAccount?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => await _context.GovernanceAccounts
            .FirstOrDefaultAsync(a => a.GovernanceAccountId == id, cancellationToken);

    public async Task<GovernanceAccount?> GetByStaffIdAsync(long staffId, CancellationToken cancellationToken = default)
        => await _context.GovernanceAccounts
            .FirstOrDefaultAsync(a => a.StaffId == staffId, cancellationToken);

    public async Task<GovernanceAccount?> GetByIdWithDetailsAsync(long id, CancellationToken cancellationToken = default)
        => await _context.GovernanceAccounts
            .Include(a => a.PerformedGovernanceActions
                .OrderByDescending(ga => ga.CreatedAt))
            .Include(a => a.ReviewedVerificationRequests
                .OrderByDescending(vr => vr.SubmittedAt))
            .FirstOrDefaultAsync(a => a.GovernanceAccountId == id, cancellationToken);

    public async Task<(IReadOnlyList<GovernanceAccount> Items, int TotalCount)> GetPagedAsync(
        string? governanceRole,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.GovernanceAccounts.AsNoTracking();

        if (isActive.HasValue)
            query = query.Where(a => a.IsActive == isActive.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(GovernanceAccount account, CancellationToken cancellationToken = default)
        => await _context.GovernanceAccounts.AddAsync(account, cancellationToken);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);
}
