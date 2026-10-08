using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Queries.Courses;

/// <summary>
/// Query: Lấy danh sách môn học có phân trang, hỗ trợ tìm kiếm và lọc.
/// </summary>
public record GetCoursesQuery(
    string? SearchTerm,
    bool? IsActive,
    int PageNumber = 1,
    int PageSize = 20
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

        var (items, totalCount) = await _repository.GetPagedAsync(
            request.SearchTerm?.Trim(),
            request.IsActive,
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
            UpdatedAt = cn.UpdatedAt
        }).ToList();

        return PagedResult<CourseDto>.Create(dtos, totalCount, pageNumber, pageSize);
    }
}
