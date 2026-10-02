using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Infrastructure.Persistence.Context;

namespace Taxonomy.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="ICourseNodeRepository"/>.
/// All queries are tracked by default; use AsNoTracking for read-only paths where specified.
/// </summary>
public sealed class CourseNodeRepository : ICourseNodeRepository
{
    private readonly TaxonomyDbContext _context;
    private readonly ILogger<CourseNodeRepository> _logger;

    public CourseNodeRepository(TaxonomyDbContext context, ILogger<CourseNodeRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<CourseNode?> GetByIdAsync(
        long courseNodeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.CourseNodes
            .FirstOrDefaultAsync(cn => cn.CourseNodeId == courseNodeId, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<CourseNode?> GetByIdWithDetailsAsync(
        long courseNodeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.CourseNodes
            .Include(cn => cn.CourseNodeTags)
            .Include(cn => cn.CurriculumCourses)
            .Include(cn => cn.CourseNodeFollowers)
            .AsNoTracking()
            .FirstOrDefaultAsync(cn => cn.CourseNodeId == courseNodeId, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<bool> ExistsByCourseCodeAsync(
        string courseCode,
        CancellationToken cancellationToken = default)
    {
        // Normalised to UPPER in the handler; DB column is case-sensitive with quoted identifiers
        return await _context.CourseNodes
            .AnyAsync(cn => cn.CourseCode == courseCode, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<(IReadOnlyList<CourseNode> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CourseNodes.AsNoTracking().AsQueryable();

        // Filter by active status
        if (isActive.HasValue)
            query = query.Where(cn => cn.IsActive == isActive.Value);

        // Full-text-style search on code and name (case-insensitive via EF.Functions.ILike for Postgres)
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm}%";
            query = query.Where(cn =>
                EF.Functions.ILike(cn.CourseCode, pattern) ||
                EF.Functions.ILike(cn.CourseName, pattern));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(cn => cn.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items.AsReadOnly(), totalCount);
    }

    /// <inheritdoc/>
    public async Task<CourseNode> AddAsync(
        CourseNode courseNode,
        CancellationToken cancellationToken = default)
    {
        var entry = await _context.CourseNodes.AddAsync(courseNode, cancellationToken);
        return entry.Entity;
    }

    /// <inheritdoc/>
    public Task UpdateAsync(
        CourseNode courseNode,
        CancellationToken cancellationToken = default)
    {
        _context.CourseNodes.Update(courseNode);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
