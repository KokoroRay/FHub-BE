using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Infrastructure.Persistence.Context;

namespace Taxonomy.Infrastructure.Persistence.Repositories;

public sealed class SemanticTagRepository : ISemanticTagRepository
{
    private readonly TaxonomyDbContext _context;
    private readonly ILogger<SemanticTagRepository> _logger;

    public SemanticTagRepository(TaxonomyDbContext context, ILogger<SemanticTagRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<SemanticTag?> GetByIdAsync(long semanticTagId, CancellationToken cancellationToken = default)
    {
        return await _context.SemanticTags
            .FirstOrDefaultAsync(t => t.SemanticTagId == semanticTagId, cancellationToken);
    }

    public async Task<SemanticTag?> GetByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default)
    {
        return await _context.SemanticTags
            .FirstOrDefaultAsync(t => t.NormalizedName == normalizedName, cancellationToken);
    }

    public async Task<bool> ExistsNormalizedNameAsync(string normalizedName, long? excludeTagId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.SemanticTags.AsQueryable();
        if (excludeTagId.HasValue)
            query = query.Where(t => t.SemanticTagId != excludeTagId.Value);

        return await query.AnyAsync(t => t.NormalizedName == normalizedName, cancellationToken);
    }

    public async Task<(IReadOnlyList<SemanticTag> Items, int TotalCount, Dictionary<long, int> UsageCounts)> GetPagedAsync(
        string? searchTerm,
        string? status,
        bool? isAiGenerated,
        string? sortBy,
        string? sortDir,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SemanticTags.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            query = query.Where(t => t.Status == normalizedStatus);
        }

        if (isAiGenerated.HasValue)
        {
            query = query.Where(t => t.IsAiGenerated == isAiGenerated.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.TagName, pattern) ||
                EF.Functions.ILike(t.NormalizedName, pattern));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Sorting
        var isAsc = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);
        query = (sortBy?.ToLowerInvariant()) switch
        {
            "tagname" or "name" => isAsc ? query.OrderBy(t => t.TagName) : query.OrderByDescending(t => t.TagName),
            "status" => isAsc ? query.OrderBy(t => t.Status) : query.OrderByDescending(t => t.Status),
            _ => isAsc ? query.OrderBy(t => t.CreatedAt) : query.OrderByDescending(t => t.CreatedAt)
        };

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var itemIds = items.Select(t => t.SemanticTagId).ToList();
        var usageCounts = new Dictionary<long, int>();

        if (itemIds.Count > 0)
        {
            // Count course node tags
            var courseNodeTagCounts = await _context.CourseNodeTags
                .AsNoTracking()
                .Where(cnt => itemIds.Contains(cnt.SemanticTagId))
                .GroupBy(cnt => cnt.SemanticTagId)
                .Select(g => new { TagId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);

            foreach (var id in itemIds)
            {
                var cnt = courseNodeTagCounts.TryGetValue(id, out var c) ? c : 0;
                usageCounts[id] = cnt;
            }
        }

        return (items.AsReadOnly(), totalCount, usageCounts);
    }

    public async Task<(int TotalUsage, int CourseNodeUsage, int ContentUsage)> GetUsageCountsAsync(long semanticTagId, CancellationToken cancellationToken = default)
    {
        var courseNodeCount = await _context.CourseNodeTags
            .AsNoTracking()
            .CountAsync(cnt => cnt.SemanticTagId == semanticTagId, cancellationToken);

        // ContentTags table in "Content" schema if accessible, or default to 0
        int contentCount = 0;
        try
        {
            // Execute raw query against Content.ContentTags if table exists
            var countObj = await _context.Database.SqlQueryRaw<int>(
                @"SELECT COUNT(*)::int AS ""Value"" FROM ""Content"".""ContentTags"" WHERE ""SemanticTagId"" = {0}",
                semanticTagId
            ).ToListAsync(cancellationToken);

            contentCount = countObj.FirstOrDefault();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Content.ContentTags could not be queried directly or table does not exist yet.");
        }

        return (courseNodeCount + contentCount, courseNodeCount, contentCount);
    }

    public async Task<SemanticTag> AddAsync(SemanticTag tag, CancellationToken cancellationToken = default)
    {
        var entry = await _context.SemanticTags.AddAsync(tag, cancellationToken);
        return entry.Entity;
    }

    public Task UpdateAsync(SemanticTag tag, CancellationToken cancellationToken = default)
    {
        _context.SemanticTags.Update(tag);
        return Task.CompletedTask;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Taxonomy.Application.DTOs.SemanticTags.MergeSemanticTagsResultDto> MergeTagsAsync(
        long destinationTagId,
        IReadOnlyList<long> sourceTagIds,
        long? performedByUserId,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate destination tag
        var destTag = await _context.SemanticTags.FirstOrDefaultAsync(t => t.SemanticTagId == destinationTagId, cancellationToken);
        if (destTag == null)
            throw new Taxonomy.Domain.Exceptions.NotFoundException(nameof(SemanticTag), destinationTagId);

        // 2. Validate source tags
        var distinctSourceIds = sourceTagIds.Where(id => id != destinationTagId).Distinct().ToList();
        var sourceTags = await _context.SemanticTags
            .Where(t => distinctSourceIds.Contains(t.SemanticTagId))
            .ToListAsync(cancellationToken);

        if (sourceTags.Count != distinctSourceIds.Count)
        {
            var foundIds = sourceTags.Select(t => t.SemanticTagId).ToHashSet();
            var missing = distinctSourceIds.First(id => !foundIds.Contains(id));
            throw new Taxonomy.Domain.Exceptions.NotFoundException(nameof(SemanticTag), missing);
        }

        // 3. Begin explicit ACID transaction
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        int affectedCourseNodeTags = 0;
        int affectedContentTags = 0;
        int affectedMutedTags = 0;

        try
        {
            // A. Taxonomy.CourseNodeTags Deduplication & Remapping
            var sourceCourseNodeTags = await _context.CourseNodeTags
                .Where(cnt => distinctSourceIds.Contains(cnt.SemanticTagId))
                .ToListAsync(cancellationToken);

            if (sourceCourseNodeTags.Count > 0)
            {
                var courseNodeIds = sourceCourseNodeTags.Select(cnt => cnt.CourseNodeId).Distinct().ToList();
                var existingDestCourseNodes = await _context.CourseNodeTags
                    .Where(cnt => cnt.SemanticTagId == destinationTagId && courseNodeIds.Contains(cnt.CourseNodeId))
                    .Select(cnt => cnt.CourseNodeId)
                    .ToHashSetAsync(cancellationToken);

                foreach (var sTag in sourceCourseNodeTags)
                {
                    if (existingDestCourseNodes.Contains(sTag.CourseNodeId))
                    {
                        _context.CourseNodeTags.Remove(sTag);
                    }
                    else
                    {
                        sTag.SemanticTagId = destinationTagId;
                        existingDestCourseNodes.Add(sTag.CourseNodeId);
                        _context.CourseNodeTags.Update(sTag);
                    }
                    affectedCourseNodeTags++;
                }
                await _context.SaveChangesAsync(cancellationToken);
            }

            // B. Content.ContentTags Deduplication & Remapping (Cross-schema)
            try
            {
                var sourceIdsCsv = string.Join(",", distinctSourceIds);
                var deleteDupSql = $@"
                    DELETE FROM ""Content"".""ContentTags"" s
                    WHERE s.""SemanticTagId"" IN ({sourceIdsCsv})
                      AND (
                           (s.""QuestionId"" IS NOT NULL AND EXISTS (SELECT 1 FROM ""Content"".""ContentTags"" d WHERE d.""SemanticTagId"" = {destinationTagId} AND d.""QuestionId"" = s.""QuestionId""))
                        OR (s.""ArticleId"" IS NOT NULL AND EXISTS (SELECT 1 FROM ""Content"".""ContentTags"" d WHERE d.""SemanticTagId"" = {destinationTagId} AND d.""ArticleId"" = s.""ArticleId""))
                        OR (s.""WorkflowId"" IS NOT NULL AND EXISTS (SELECT 1 FROM ""Content"".""ContentTags"" d WHERE d.""SemanticTagId"" = {destinationTagId} AND d.""WorkflowId"" = s.""WorkflowId""))
                        OR (s.""CourseReviewId"" IS NOT NULL AND EXISTS (SELECT 1 FROM ""Content"".""ContentTags"" d WHERE d.""SemanticTagId"" = {destinationTagId} AND d.""CourseReviewId"" = s.""CourseReviewId""))
                        OR (s.""StudyMaterialId"" IS NOT NULL AND EXISTS (SELECT 1 FROM ""Content"".""ContentTags"" d WHERE d.""SemanticTagId"" = {destinationTagId} AND d.""StudyMaterialId"" = s.""StudyMaterialId""))
                      );";
                await _context.Database.ExecuteSqlRawAsync(deleteDupSql, cancellationToken);

                var updateContentSql = $@"
                    UPDATE ""Content"".""ContentTags""
                    SET ""SemanticTagId"" = {destinationTagId}
                    WHERE ""SemanticTagId"" IN ({sourceIdsCsv});";
                affectedContentTags = await _context.Database.ExecuteSqlRawAsync(updateContentSql, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Content.ContentTags could not be updated or does not exist in local database.");
            }

            // C. Profile.MutedTags Deduplication & Remapping (Cross-schema)
            try
            {
                var sourceIdsCsv = string.Join(",", distinctSourceIds);
                var deleteDupMutedSql = $@"
                    DELETE FROM ""Profile"".""MutedTags"" s
                    WHERE s.""SemanticTagId"" IN ({sourceIdsCsv})
                      AND EXISTS (
                          SELECT 1 FROM ""Profile"".""MutedTags"" d 
                          WHERE d.""SemanticTagId"" = {destinationTagId} 
                            AND d.""ProfileId"" = s.""ProfileId""
                      );";
                await _context.Database.ExecuteSqlRawAsync(deleteDupMutedSql, cancellationToken);

                var updateMutedSql = $@"
                    UPDATE ""Profile"".""MutedTags""
                    SET ""SemanticTagId"" = {destinationTagId}
                    WHERE ""SemanticTagId"" IN ({sourceIdsCsv});";
                affectedMutedTags = await _context.Database.ExecuteSqlRawAsync(updateMutedSql, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Profile.MutedTags could not be updated or does not exist in local database.");
            }

            // D. Deactivate source tags and update audit info
            var mergeNote = $"[Merged into #{destinationTagId}: {destTag.TagName}]";
            foreach (var sTag in sourceTags)
            {
                sTag.Status = "INACTIVE";
                sTag.Description = string.IsNullOrWhiteSpace(sTag.Description)
                    ? mergeNote
                    : $"{sTag.Description} {mergeNote}";
                sTag.UpdatedAt = DateTime.UtcNow;
                _context.SemanticTags.Update(sTag);
            }

            destTag.UpdatedAt = DateTime.UtcNow;
            _context.SemanticTags.Update(destTag);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new Taxonomy.Application.DTOs.SemanticTags.MergeSemanticTagsResultDto
            {
                DestinationTagId = destinationTagId,
                DestinationTagName = destTag.TagName,
                MergedSourceTagIds = distinctSourceIds.AsReadOnly(),
                AffectedCourseNodeTags = affectedCourseNodeTags,
                AffectedContentTags = affectedContentTags,
                AffectedMutedTags = affectedMutedTags,
                Message = $"Gộp thành công {distinctSourceIds.Count} thẻ nguồn vào thẻ '{destTag.TagName}'."
            };
        }
        catch (Exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
