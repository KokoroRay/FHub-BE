using System.Threading.Tasks;
using Identity.Domain.Entities;

namespace Identity.Infrastructure.Persistence.Repositories;

public class ActiveSessionRepository
{
    public Task SaveAsync(ActiveSession session) => Task.CompletedTask;
}
