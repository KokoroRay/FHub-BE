using Taxonomy.Domain.Entities;

namespace Taxonomy.Domain.Interfaces;

/// <summary>
/// Domain repository interface for managing <see cref="Specialization"/> persistence.
/// </summary>
public interface ISpecializationRepository
{
    Task<Specialization?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Specialization?> GetByIdWithRelationsAsync(long id, CancellationToken cancellationToken = default);
    Task<Specialization?> GetByCodeAsync(long majorId, string code, CancellationToken cancellationToken = default);
    Task<(IEnumerable<Specialization> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        long? majorId,
        bool? isActive,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsCodeAsync(long majorId, string code, long? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasLinkedCurriculaAsync(long specializationId, CancellationToken cancellationToken = default);
    Task AddAsync(Specialization specialization, CancellationToken cancellationToken = default);
    void Update(Specialization specialization);
    void Delete(Specialization specialization);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
