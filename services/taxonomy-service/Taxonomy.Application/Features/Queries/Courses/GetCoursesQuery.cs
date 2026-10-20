using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Queries.Courses;

/// <summary>
/// Query: Lấy danh sách môn học có phân trang, hỗ trợ tìm kiếm và lọc phong phú (UC18.1 / WBS 16.2).
/// Hỗ trợ tìm theo từ khóa (Mã môn / Tên môn), Campus, Major, Semester, Tags, trạng thái và người dùng hiện tại (để tính is_following).
/// </summary>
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

public sealed class GetCoursesQueryHandler : IRequestHandler<GetCoursesQuery, PagedResult<CourseDto>>
{
    private readonly ICourseNodeRepository _repository;

    public GetCoursesQueryHandler(ICourseNodeRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<CourseDto>> Handle(GetCoursesQuery request, CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        var pageSize = request.PageSize < 1 ? 20 : request.PageSize;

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
