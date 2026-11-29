using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

// Giao diện repository ghi nhận lịch sử hành động quản trị GovernanceAction.
public interface IGovernanceActionRepository
{
    Task AddAsync(GovernanceAction action, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
