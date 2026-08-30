using System;
using System.Threading.Tasks;

namespace Governance.Application.Interfaces;

public interface IGovernanceRepository
{
    Task<global::Governance.Domain.Entities.Governance?> GetByIdAsync(Guid id);
    Task AddAsync(global::Governance.Domain.Entities.Governance entity);
}
