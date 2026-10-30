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
        return await _context.Courses
            .FirstOrDefaultAsync(cn => cn.CourseId == courseNodeId, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<CourseNode?> GetByIdWithDetailsAsync(
        long courseNodeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Courses
            .Include(cn => cn.CourseTags)
                .ThenInclude(ct => ct.SemanticTag)
            .Include(cn => cn.CurriculumCourses)
                .ThenInclude(cc => cc.Curriculum)
                    .ThenInclude(c => c.Specialization)
                        .ThenInclude(s => s.Major)
            .Include(cn => cn.CourseFollowers)
            .AsNoTracking()
            .FirstOrDefaultAsync(cn => cn.CourseId == courseNodeId, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<bool> ExistsByCourseCodeAsync(
        string courseCode,
        CancellationToken cancellationToken = default)
    {
        // Normalised to UPPER in the handler; DB column is case-sensitive with quoted identifiers
        return await _context.Courses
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
        var query = _context.Courses.AsNoTracking().AsQueryable();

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
    public async Task<(IReadOnlyList<CourseNode> Items, int TotalCount, Dictionary<long, int> FollowersCounts, HashSet<long> FollowedCourseIds)> GetPagedWithFiltersAsync(
        string? searchTerm,
        long? campusId,
        long? majorId,
        short? semesterNumber,
        long? tagId,
        string? tagName,
        bool? isActive,
        long? currentUserId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Courses.AsNoTracking().AsQueryable();

        // 1. Lọc theo trạng thái hoạt động (mặc định cho sinh viên là true)
        if (isActive.HasValue)
            query = query.Where(cn => cn.IsActive == isActive.Value);

        // 2. Tìm kiếm theo mã hoặc tên môn học
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(cn =>
                EF.Functions.ILike(cn.CourseCode, pattern) ||
                EF.Functions.ILike(cn.CourseName, pattern));
        }

        // 3. Lọc theo Campus
        if (campusId.HasValue && campusId.Value > 0)
        {
            query = query.Where(cn => cn.CurriculumCourses.Any(cc =>
                cc.Curriculum.Specialization.Major.CampusMajors.Any(cm => cm.CampusId == campusId.Value && cm.IsActive)));
        }

        // 4. Lọc theo Major
        if (majorId.HasValue && majorId.Value > 0)
        {
            query = query.Where(cn => cn.CurriculumCourses.Any(cc =>
                cc.Curriculum.Specialization.MajorId == majorId.Value));
        }

        // 5. Lọc theo học kỳ (Semester)
        if (semesterNumber.HasValue && semesterNumber.Value > 0)
        {
            query = query.Where(cn => cn.CurriculumCourses.Any(cc =>
                cc.SemesterNumber == semesterNumber.Value));
        }

        // 6. Lọc theo SemanticTag ID
        if (tagId.HasValue && tagId.Value > 0)
        {
            query = query.Where(cn => cn.CourseTags.Any(ct => ct.SemanticTagId == tagId.Value));
        }

        // 7. Lọc theo SemanticTag Tên
        if (!string.IsNullOrWhiteSpace(tagName))
        {
            var tagPattern = $"%{tagName.Trim()}%";
            query = query.Where(cn => cn.CourseTags.Any(ct =>
                EF.Functions.ILike(ct.SemanticTag.TagName, tagPattern) ||
                EF.Functions.ILike(ct.SemanticTag.NormalizedName, tagPattern)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(cn => cn.CourseTags)
                .ThenInclude(ct => ct.SemanticTag)
            .OrderByDescending(cn => cn.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var courseIds = items.Select(i => i.CourseId).ToList();
        var followersCounts = new Dictionary<long, int>();
        var followedCourseIds = new HashSet<long>();

        if (courseIds.Count > 0)
        {
            followersCounts = await _context.CourseFollowers
                .Where(cf => courseIds.Contains(cf.CourseId) && cf.UnfollowedAt == null)
                .GroupBy(cf => cf.CourseId)
                .Select(g => new { CourseId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CourseId, x => x.Count, cancellationToken);

            if (currentUserId.HasValue && currentUserId.Value > 0)
            {
                var followedIds = await _context.CourseFollowers
                    .Where(cf => courseIds.Contains(cf.CourseId) && cf.UserId == currentUserId.Value && cf.UnfollowedAt == null)
                    .Select(cf => cf.CourseId)
                    .ToListAsync(cancellationToken);
                followedCourseIds = new HashSet<long>(followedIds);
            }
        }

        return (items.AsReadOnly(), totalCount, followersCounts, followedCourseIds);
    }

    /// <inheritdoc/>
    public async Task<CourseNode> AddAsync(
        CourseNode courseNode,
        CancellationToken cancellationToken = default)
    {
        var entry = await _context.Courses.AddAsync(courseNode, cancellationToken);
        return entry.Entity;
    }

    /// <inheritdoc/>
    public Task UpdateAsync(
        CourseNode courseNode,
        CancellationToken cancellationToken = default)
    {
        _context.Courses.Update(courseNode);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task<CourseFollower?> GetFollowerAsync(
        long courseId,
        long userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.CourseFollowers
            .FirstOrDefaultAsync(cf => cf.CourseId == courseId && cf.UserId == userId, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task AddFollowerAsync(
        CourseFollower follower,
        CancellationToken cancellationToken = default)
    {
        await _context.CourseFollowers.AddAsync(follower, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<int> GetFollowersCountAsync(
        long courseId,
        CancellationToken cancellationToken = default)
    {
        return await _context.CourseFollowers
            .CountAsync(cf => cf.CourseId == courseId && cf.UnfollowedAt == null, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
