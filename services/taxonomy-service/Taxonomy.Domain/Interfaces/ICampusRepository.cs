using Taxonomy.Domain.Entities;

namespace Taxonomy.Domain.Interfaces;

public interface ICampusRepository
{
    Task<Campus?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Campus?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<(IEnumerable<Campus> Items, int TotalCount)> GetPagedListAsync(int pageNumber, int pageSize, string? searchTerm, bool? isActive, CancellationToken cancellationToken = default);
    Task<bool> ExistsCodeAsync(string code, long? excludeId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Campus campus, CancellationToken cancellationToken = default);
    void Update(Campus campus);
    void Delete(Campus campus);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
