using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Academic.Taxonomy.Domain.Entities;

namespace Academic.Taxonomy.Application.Interfaces;

public interface ICampusRepository
{
    Task<Campus?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Campus>> GetAllAsync(string? searchTerm = null, CancellationToken cancellationToken = default);
    Task<Campus?> GetByNameAsync(string campusName, CancellationToken cancellationToken = default);
    Task AddAsync(Campus campus, CancellationToken cancellationToken = default);
    Task UpdateAsync(Campus campus, CancellationToken cancellationToken = default);
    Task DeleteAsync(Campus campus, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> IsInUseAsync(int campusId, CancellationToken cancellationToken = default);
}
