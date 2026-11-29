using Taxonomy.Domain.Entities;

namespace Taxonomy.Application.Interfaces;

// Hợp đồng repository cho aggregate CourseNode (được triển khai ở tầng Infrastructure)
public interface ICourseNodeRepository
{
    // Lấy một môn học theo khóa chính, trả về null nếu không tồn tại
    Task<CourseNode?> GetByIdAsync(long courseNodeId, CancellationToken cancellationToken = default);

    // Lấy một môn học kèm các navigation property liên quan
    Task<CourseNode?> GetByIdWithDetailsAsync(long courseNodeId, CancellationToken cancellationToken = default);

    // Kiểm tra xem mã môn học (CourseCode) đã tồn tại hay chưa
    Task<bool> ExistsByCourseCodeAsync(string courseCode, CancellationToken cancellationToken = default);

    // Lấy danh sách môn học phân trang theo từ khóa tìm kiếm và trạng thái hoạt động
    Task<(IReadOnlyList<CourseNode> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    // Lấy danh sách môn học phân trang kèm bộ lọc nâng cao, tag, số người theo dõi và trạng thái theo dõi của người dùng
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

    // Thêm mới môn học và trả về entity đã lưu
    Task<CourseNode> AddAsync(CourseNode courseNode, CancellationToken cancellationToken = default);

    // Cập nhật thông tin môn học hiện có
    Task UpdateAsync(CourseNode courseNode, CancellationToken cancellationToken = default);

    // Lấy bản ghi theo dõi môn học theo cặp môn học - người dùng, trả về null nếu chưa từng theo dõi
    Task<CourseFollower?> GetFollowerAsync(long courseId, long userId, CancellationToken cancellationToken = default);

    // Thêm mới bản ghi theo dõi môn học
    Task AddFollowerAsync(CourseFollower follower, CancellationToken cancellationToken = default);

    // Đếm số lượng người dùng đang theo dõi môn học
    Task<int> GetFollowersCountAsync(long courseId, CancellationToken cancellationToken = default);

    // Lưu toàn bộ thay đổi đang chờ xuống cơ sở dữ liệu
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
