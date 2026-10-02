using Taxonomy.Domain.Entities;

namespace Taxonomy.Domain.Interfaces;

/// <summary>
/// Domain repository interface for managing <see cref="Major"/> persistence.
/// </summary>
public interface IMajorRepository
{
    Task<Major?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Major?> GetByIdWithRelationsAsync(long id, CancellationToken cancellationToken = default);
    Task<Major?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<Major?> GetByCodeWithRelationsAsync(string code, CancellationToken cancellationToken = default);
    Task<(IEnumerable<Major> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        bool? isActive,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsCodeAsync(string code, long? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasLinkedAssociationsAsync(long majorId, CancellationToken cancellationToken = default);
    Task AddAsync(Major major, CancellationToken cancellationToken = default);
    void Update(Major major);
    void Delete(Major major);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds or links a course node to a major's curriculum under a given semester.
    /// </summary>
    Task AddCourseToCurriculumAsync(
        long majorId,
        short semesterNumber,
        string courseCode,
        string courseTitle,
        short credits,
        List<string>? prerequisites,
        bool isMandatory,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a course node from a major's curriculum in a given semester.
    /// </summary>
    Task<bool> RemoveCourseFromCurriculumAsync(
        long majorId,
        short semesterNumber,
        string courseCode,
        CancellationToken cancellationToken = default);
}
