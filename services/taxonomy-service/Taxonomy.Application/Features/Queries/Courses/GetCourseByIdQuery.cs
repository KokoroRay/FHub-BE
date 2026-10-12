using MediatR;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Queries.Courses;

/// <summary>
/// Query: Lấy chi tiết môn học theo ID.
/// </summary>
public record GetCourseByIdQuery(long CourseId) : IRequest<CourseDetailDto>;

public sealed class GetCourseByIdQueryHandler : IRequestHandler<GetCourseByIdQuery, CourseDetailDto>
{
    private readonly ICourseNodeRepository _repository;

    public GetCourseByIdQueryHandler(ICourseNodeRepository repository)
    {
        _repository = repository;
    }

    public async Task<CourseDetailDto> Handle(GetCourseByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.CourseId <= 0)
            throw new ValidationException(nameof(request.CourseId), "ID môn học không hợp lệ.");

        // Dùng GetByIdWithDetailsAsync nếu muốn lấy thêm quan hệ, nhưng hiện tại trả về DTO cơ bản
        var cn = await _repository.GetByIdWithDetailsAsync(request.CourseId, cancellationToken);
        
        if (cn == null)
            throw new NotFoundException(nameof(CourseNode), request.CourseId);

        return new CourseDetailDto
        {
            CourseId = cn.CourseNodeId,
            CourseCode = cn.CourseCode,
            CourseName = cn.CourseName,
            Description = cn.Description,
            CreditCount = cn.CreditCount,
            IsActive = cn.IsActive,
            CreatedByStaffId = cn.CreatedByStaffId,
            UpdatedByStaffId = cn.UpdatedByStaffId,
            CreatedAt = cn.CreatedAt,
            UpdatedAt = cn.UpdatedAt
        };
    }
}
