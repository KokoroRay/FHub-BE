using System;
using System.Threading.Tasks;

namespace Profile.Application.Interfaces;

public interface IProfileRepository
{
    Task<global::Profile.Domain.Entities.Profile?> GetByIdAsync(Guid id);
    Task AddAsync(global::Profile.Domain.Entities.Profile entity);
}
