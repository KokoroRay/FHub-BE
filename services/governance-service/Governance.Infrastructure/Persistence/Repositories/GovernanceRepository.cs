using System;
using System.Threading.Tasks;
using Governance.Application.Interfaces;

namespace Governance.Infrastructure.Persistence.Repositories;

public class GovernanceRepository : IGovernanceRepository
{
    public Task<global::Governance.Domain.Entities.Governance?> GetByIdAsync(Guid id) => Task.FromResult<global::Governance.Domain.Entities.Governance?>(null);
    public Task AddAsync(global::Governance.Domain.Entities.Governance entity) => Task.CompletedTask;
}
