using Taxonomy.Domain.Entities;

namespace Taxonomy.Application.Interfaces;

/// <summary>
/// Repository contract for SemanticTag entity and its associations.
/// </summary>
public interface ISemanticTagRepository
{
    Task<SemanticTag?> GetByIdAsync(long semanticTagId, CancellationToken cancellationToken = default);

    Task<SemanticTag?> GetByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default);

    Task<bool> ExistsNormalizedNameAsync(string normalizedName, long? excludeTagId = null, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<SemanticTag> Items, int TotalCount, Dictionary<long, int> UsageCounts)> GetPagedAsync(
        string? searchTerm,
        string? status,
        bool? isAiGenerated,
        string? sortBy,
        string? sortDir,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<(int TotalUsage, int CourseNodeUsage, int ContentUsage)> GetUsageCountsAsync(long semanticTagId, CancellationToken cancellationToken = default);

    Task<SemanticTag> AddAsync(SemanticTag tag, CancellationToken cancellationToken = default);

    Task UpdateAsync(SemanticTag tag, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<Taxonomy.Application.DTOs.SemanticTags.MergeSemanticTagsResultDto> MergeTagsAsync(
        long destinationTagId,
        IReadOnlyList<long> sourceTagIds,
        long? performedByUserId,
        CancellationToken cancellationToken = default);
}
