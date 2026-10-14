using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

/// <summary>
/// Repository contract for ManualVerificationRequest aggregate.
/// </summary>
public interface IVerificationRequestRepository
{
    Task<ManualVerificationRequest?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<ManualVerificationRequest?> GetPendingByAccountIdAsync(long requesterAccountId, CancellationToken cancellationToken = default);
    Task<ManualVerificationRequest?> GetLatestByUserIdAsync(long userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ManualVerificationRequest>> GetListAsync(string? status, int pageNumber = 1, int pageSize = 50, CancellationToken cancellationToken = default);
    Task AddAsync(ManualVerificationRequest request, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
