using System;
using System.Threading.Tasks;

namespace Content.Application.Interfaces;

public interface IContentRepository
{
    Task<global::Content.Domain.Entities.Content?> GetByIdAsync(Guid id);
    Task AddAsync(global::Content.Domain.Entities.Content entity);
}
