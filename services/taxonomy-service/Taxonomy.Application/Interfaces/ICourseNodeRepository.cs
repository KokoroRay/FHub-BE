using Taxonomy.Domain.Entities;

namespace Taxonomy.Application.Interfaces;

/// <summary>
/// Repository contract for CourseNode aggregate.
/// Implementations live in the Infrastructure layer.
/// </summary>
public interface ICourseNodeRepository
{
    /// <summary>Retrieves a single CourseNode by its primary key, or null if not found.</summary>
    Task<CourseNode?> GetByIdAsync(long courseNodeId, CancellationToken cancellationToken = default);

    /// <summary>Retrieves a single CourseNode including related navigation properties.</summary>
    Task<CourseNode?> GetByIdWithDetailsAsync(long courseNodeId, CancellationToken cancellationToken = default);

    /// <summary>Returns true when a CourseNode with the given CourseCode exists.</summary>
    Task<bool> ExistsByCourseCodeAsync(string courseCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a page of CourseNodes matching the given filters.
    /// </summary>
    Task<(IReadOnlyList<CourseNode> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a page of CourseNodes with rich student filters, tag includes, followers counts, and follow status.
    /// </summary>
    Task<(IReadOnlyList<CourseNode> Items, int TotalCount, Dictionary<long, int> FollowersCounts, HashSet<long> FollowedCourseIds)> GetPagedWithFiltersAsync(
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
        CancellationToken cancellationToken = default);

    /// <summary>Persists a new CourseNode and returns the saved entity.</summary>
    Task<CourseNode> AddAsync(CourseNode courseNode, CancellationToken cancellationToken = default);

    /// <summary>Persists changes to an existing CourseNode.</summary>
    Task UpdateAsync(CourseNode courseNode, CancellationToken cancellationToken = default);

    /// <summary>Retrieves a CourseFollower record for a given course and user, or null if never followed.</summary>
    Task<CourseFollower?> GetFollowerAsync(long courseId, long userId, CancellationToken cancellationToken = default);

    /// <summary>Persists a new CourseFollower record.</summary>
    Task AddFollowerAsync(CourseFollower follower, CancellationToken cancellationToken = default);

    /// <summary>Returns the count of active followers for a given course.</summary>
    Task<int> GetFollowersCountAsync(long courseId, CancellationToken cancellationToken = default);

    /// <summary>Saves all pending changes to the database.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
