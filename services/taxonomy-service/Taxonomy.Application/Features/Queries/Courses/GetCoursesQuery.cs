using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Queries.Courses;

// Query lấy danh sách môn học phân trang kèm bộ lọc theo từ khóa, cơ sở, ngành, học kỳ, tag và trạng thái theo dõi (UC18.1 / WBS 16.2)
public record GetCoursesQuery(
    string? SearchTerm = null,
    bool? IsActive = true,
    int PageNumber = 1,
    int PageSize = 20,
    long? CampusId = null,
    long? MajorId = null,
    short? SemesterNumber = null,
    long? TagId = null,
    string? TagName = null,
    long? CurrentUserId = null
) : IRequest<PagedResult<CourseDto>>;

// Handler xử lý truy vấn danh sách môn học phân trang có lọc nâng cao
public sealed class GetCoursesQueryHandler : IRequestHandler<GetCoursesQuery, PagedResult<CourseDto>>
{
    private readonly ICourseNodeRepository _repository;

    public GetCoursesQueryHandler(ICourseNodeRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<CourseDto>> Handle(GetCoursesQuery request, CancellationToken cancellationToken)
    {
        // Chuẩn hóa tham số phân trang về giá trị hợp lệ mặc định
        var pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        var pageSize = request.PageSize < 1 ? 20 : request.PageSize;

        // Truy vấn danh sách môn học kèm số người theo dõi và danh sách môn người dùng đang theo dõi
        var (items, totalCount, followersCounts, followedCourseIds) = await _repository.GetPagedWithFiltersAsync(
            request.SearchTerm?.Trim(),
            request.CampusId,
            request.MajorId,
            request.SemesterNumber,
            request.TagId,
            request.TagName,
            request.IsActive,
            request.CurrentUserId,
            pageNumber,
            pageSize,
            cancellationToken);

        // Ánh xạ sang CourseDto kèm tag và thông tin theo dõi
        var dtos = items.Select(cn => new CourseDto
        {
            CourseId = cn.CourseNodeId,
            CourseCode = cn.CourseCode,
            CourseName = cn.CourseName,
            Description = cn.Description,
            CreditCount = cn.CreditCount,
            IsActive = cn.IsActive,
            CreatedAt = cn.CreatedAt,
            UpdatedAt = cn.UpdatedAt,
            IsFollowing = followedCourseIds.Contains(cn.CourseNodeId),
            FollowersCount = followersCounts.TryGetValue(cn.CourseNodeId, out var count) ? count : 0,
            Tags = cn.CourseTags?
                .Where(ct => ct.SemanticTag != null)
                .Select(ct => ct.SemanticTag.TagName)
                .Distinct()
                .ToList() ?? new List<string>()
        }).ToList();

        return PagedResult<CourseDto>.Create(dtos, totalCount, pageNumber, pageSize);
    }
}
