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
                r.RequesterUserId == requesterAccountId
                && r.Status == "PENDING", cancellationToken);

    public async Task<ManualVerificationRequest?> GetLatestByUserIdAsync(
        long userId,
        CancellationToken cancellationToken = default)
        => await _context.ManualVerificationRequests
            .OrderByDescending(r => r.SubmittedAt)
            .FirstOrDefaultAsync(r => r.RequesterUserId == userId, cancellationToken);

    public async Task<IReadOnlyList<ManualVerificationRequest>> GetListAsync(
        string? status,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ManualVerificationRequests.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => r.Status == status.ToUpper());
        }

        return await query
            .OrderByDescending(r => r.SubmittedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ManualVerificationRequest request, CancellationToken cancellationToken = default)
        => await _context.ManualVerificationRequests.AddAsync(request, cancellationToken);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);
}
