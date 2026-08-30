using System;
using System.Threading.Tasks;
using Content.Application.Interfaces;

namespace Content.Infrastructure.Persistence.Repositories;

public class ContentRepository : IContentRepository
{
    public Task<global::Content.Domain.Entities.Content?> GetByIdAsync(Guid id) => Task.FromResult<global::Content.Domain.Entities.Content?>(null);
    public Task AddAsync(global::Content.Domain.Entities.Content entity) => Task.CompletedTask;
}
