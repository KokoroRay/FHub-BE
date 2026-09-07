using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Academic.Taxonomy.Domain.Entities;

namespace Academic.Taxonomy.Application.Interfaces;

public interface IMajorRepository
{
    Task<Major?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Major>> GetAllAsync(string? searchTerm = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> IsNameUniqueAsync(string majorName, int campusId, int? excludeMajorId = null, CancellationToken cancellationToken = default);
    Task<bool> IsInUseAsync(int majorId, CancellationToken cancellationToken = default);
    Task AddAsync(Major major, CancellationToken cancellationToken = default);
    Task UpdateAsync(Major major, CancellationToken cancellationToken = default);
    Task DeleteAsync(Major major, CancellationToken cancellationToken = default);
}
