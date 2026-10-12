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
}
