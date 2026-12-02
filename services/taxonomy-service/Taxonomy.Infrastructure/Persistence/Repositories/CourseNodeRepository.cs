using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Infrastructure.Persistence.Context;

namespace Taxonomy.Infrastructure.Persistence.Repositories;

/*
 * LUỒNG DỮ LIỆU COURSE NODE REPOSITORY (TỪ TRÊN XUỐNG DƯỚI):
 * 1. Nhận yêu cầu truy vấn/lưu trữ từ các Command/Query Handler của `Courses` (`FollowCourseCommand`, `GetCoursesQuery`, ...).
 * 2. Thao tác trực tiếp với `TaxonomyDbContext` (PostgreSQL schema `"Taxonomy"`): bảng `Course`, `SemanticTags`, `Curricula`, `CourseFollowers`.
 * 3. Trả entity `CourseNode` / `CourseFollower` / danh sách phân trang ngược về tầng Application Handler.
 */

// Triển khai EF Core cho ICourseNodeRepository quản lý truy vấn môn học, phân cấp khung chương trình và lượt theo dõi
public sealed class CourseNodeRepository : ICourseNodeRepository
{
    private readonly TaxonomyDbContext _context;
    private readonly ILogger<CourseNodeRepository> _logger;

    public CourseNodeRepository(TaxonomyDbContext context, ILogger<CourseNodeRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    // Lấy thông tin môn học theo Id (có tracking để phục vụ cập nhật)
    public async Task<CourseNode?> GetByIdAsync(
        long courseNodeId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Courses
            .FirstOrDefaultAsync(cn => cn.CourseId == courseNodeId, cancellationToken);
    }

    // Lấy chi tiết môn học kèm toàn bộ thẻ ngữ nghĩa, cây khung chương trình -> chuyên ngành -> ngành và người theo dõi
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

    // Kiểm tra mã môn học đã tồn tại chưa (mã đã được chuẩn hóa chữ in hoa ở tầng handler)
    public async Task<bool> ExistsByCourseCodeAsync(
        string courseCode,
        CancellationToken cancellationToken = default)
    {
        return await _context.Courses
            .AnyAsync(cn => cn.CourseCode == courseCode, cancellationToken);
    }

    // Lấy danh sách môn học có phân trang, lọc trạng thái và tìm kiếm theo mã/tên (dùng ILike cho PostgreSQL)
    public async Task<(IReadOnlyList<CourseNode> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Courses.AsNoTracking().AsQueryable();

        // Lọc theo trạng thái hoạt động
        if (isActive.HasValue)
            query = query.Where(cn => cn.IsActive == isActive.Value);

        // Tìm kiếm không phân biệt hoa thường theo mã môn hoặc tên môn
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

    // Truy vấn danh sách môn học theo bộ lọc phân cấp (Campus -> Major -> Semester -> Tag) kèm số lượt theo dõi và trạng thái theo dõi của người dùng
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

        // 3. Lọc theo cơ sở đào tạo (duyệt qua Curriculum -> Specialization -> Major -> CampusMajors)
        if (campusId.HasValue && campusId.Value > 0)
        {
            query = query.Where(cn => cn.CurriculumCourses.Any(cc =>
                cc.Curriculum.Specialization.Major.CampusMajors.Any(cm => cm.CampusId == campusId.Value && cm.IsActive)));
        }

        // 4. Lọc theo ngành đào tạo (Major)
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

        // 6. Lọc theo Id thẻ ngữ nghĩa
        if (tagId.HasValue && tagId.Value > 0)
        {
            query = query.Where(cn => cn.CourseTags.Any(ct => ct.SemanticTagId == tagId.Value));
        }

        // 7. Lọc theo tên thẻ ngữ nghĩa
        if (!string.IsNullOrWhiteSpace(tagName))
        {
            var tagPattern = $"%{tagName.Trim()}%";
            query = query.Where(cn => cn.CourseTags.Any(ct =>
                EF.Functions.ILike(ct.SemanticTag.TagName, tagPattern) ||
                EF.Functions.ILike(ct.SemanticTag.NormalizedName, tagPattern)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Nạp trang hiện tại kèm danh sách thẻ ngữ nghĩa của từng môn học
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

        // Truy vấn gộp số lượng người đang theo dõi và tập môn học người dùng hiện tại đã theo dõi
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

    // Thêm mới môn học vào DbContext
    public async Task<CourseNode> AddAsync(
        CourseNode courseNode,
        CancellationToken cancellationToken = default)
    {
        var entry = await _context.Courses.AddAsync(courseNode, cancellationToken);
        return entry.Entity;
    }

    // Đánh dấu cập nhật thông tin môn học
    public Task UpdateAsync(
        CourseNode courseNode,
        CancellationToken cancellationToken = default)
    {
        _context.Courses.Update(courseNode);
        return Task.CompletedTask;
    }

    // Tìm bản ghi theo dõi giữa một người dùng và một môn học
    public async Task<CourseFollower?> GetFollowerAsync(
        long courseId,
        long userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.CourseFollowers
            .FirstOrDefaultAsync(cf => cf.CourseId == courseId && cf.UserId == userId, cancellationToken);
    }

    // Thêm mới bản ghi người dùng theo dõi môn học
    public async Task AddFollowerAsync(
        CourseFollower follower,
        CancellationToken cancellationToken = default)
    {
        await _context.CourseFollowers.AddAsync(follower, cancellationToken);
    }

    // Đếm tổng số người dùng hiện đang theo dõi môn học (chưa hủy theo dõi)
    public async Task<int> GetFollowersCountAsync(
        long courseId,
        CancellationToken cancellationToken = default)
    {
        return await _context.CourseFollowers
            .CountAsync(cf => cf.CourseId == courseId && cf.UnfollowedAt == null, cancellationToken);
    }

    // Lưu mọi thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
