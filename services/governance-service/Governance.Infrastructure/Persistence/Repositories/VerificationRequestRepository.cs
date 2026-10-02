using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Governance.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of IVerificationRequestRepository.
/// </summary>
public sealed class VerificationRequestRepository : IVerificationRequestRepository
{
    private readonly GovernanceDbContext _context;

    public VerificationRequestRepository(GovernanceDbContext context)
    {
        _context = context;
    }

    public async Task<ManualVerificationRequest?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => await _context.ManualVerificationRequests
            .FirstOrDefaultAsync(r => r.ManualVerificationRequestId == id, cancellationToken);

    public async Task<ManualVerificationRequest?> GetPendingByAccountIdAsync(
        long requesterAccountId,
        CancellationToken cancellationToken = default)
        => await _context.ManualVerificationRequests
            .FirstOrDefaultAsync(r =>
                r.RequesterAccountId == requesterAccountId
                && r.Status == "PENDING", cancellationToken);

    public async Task AddAsync(ManualVerificationRequest request, CancellationToken cancellationToken = default)
        => await _context.ManualVerificationRequests.AddAsync(request, cancellationToken);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);
}
