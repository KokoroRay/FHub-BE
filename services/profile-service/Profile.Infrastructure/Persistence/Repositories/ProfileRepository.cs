using System;
using System.Threading.Tasks;
using Profile.Application.Interfaces;

namespace Profile.Infrastructure.Persistence.Repositories;

public class ProfileRepository : IProfileRepository
{
    public Task<global::Profile.Domain.Entities.Profile?> GetByIdAsync(Guid id) => Task.FromResult<global::Profile.Domain.Entities.Profile?>(null);
    public Task AddAsync(global::Profile.Domain.Entities.Profile entity) => Task.CompletedTask;
}
