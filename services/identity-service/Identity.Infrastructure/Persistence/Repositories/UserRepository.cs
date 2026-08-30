using System.Threading.Tasks;
using Identity.Domain.Entities;
using Identity.Application.Interfaces;

namespace Identity.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id) => Task.FromResult<User?>(null);
    public Task<User?> GetByEmailAsync(string email) => Task.FromResult<User?>(null);
    public Task AddAsync(User user) => Task.CompletedTask;
}
