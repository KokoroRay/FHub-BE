using MediatR;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Queries.Courses;

/// <summary>
/// Query: Lấy chi tiết không gian môn học (Course Node Detail - UC18.2 / WBS 16.3).
/// Trả về metadata, tags, danh sách chương trình đào tạo & ngành liên kết, số followers và trạng thái theo dõi.
/// </summary>
public record GetCourseByIdQuery(long CourseId, long? CurrentUserId = null) : IRequest<CourseDetailDto>;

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

        var cn = await _repository.GetByIdWithDetailsAsync(request.CourseId, cancellationToken);
        
        if (cn == null)
            throw new NotFoundException(nameof(CourseNode), request.CourseId);

        var isFollowing = false;
        var followersCount = 0;

        if (cn.CourseFollowers != null)
        {
            followersCount = cn.CourseFollowers.Count(cf => cf.UnfollowedAt == null);
            if (request.CurrentUserId.HasValue && request.CurrentUserId.Value > 0)
            {
                isFollowing = cn.CourseFollowers.Any(cf => cf.UserId == request.CurrentUserId.Value && cf.UnfollowedAt == null);
            }
        }

        var tags = cn.CourseTags?
            .Where(ct => ct.SemanticTag != null)
            .Select(ct => ct.SemanticTag.TagName)
            .Distinct()
            .ToList() ?? new List<string>();

        var curricula = cn.CurriculumCourses?
            .Select(cc => new CourseCurriculumInfoDto
            {
                CurriculumId = cc.CurriculumId,
                CurriculumCode = cc.Curriculum?.CurriculumCode ?? string.Empty,
                CurriculumName = cc.Curriculum?.CurriculumName ?? string.Empty,
                SpecializationId = cc.Curriculum?.SpecializationId ?? 0,
                SpecializationCode = cc.Curriculum?.Specialization?.SpecializationCode ?? string.Empty,
                SpecializationName = cc.Curriculum?.Specialization?.SpecializationName ?? string.Empty,
                MajorId = cc.Curriculum?.Specialization?.MajorId ?? 0,
                MajorCode = cc.Curriculum?.Specialization?.Major?.MajorCode ?? string.Empty,
                MajorName = cc.Curriculum?.Specialization?.Major?.MajorName ?? string.Empty,
                SemesterNumber = cc.SemesterNumber,
                IsRequired = cc.IsRequired
            }).ToList() ?? new List<CourseCurriculumInfoDto>();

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
            UpdatedAt = cn.UpdatedAt,
            IsFollowing = isFollowing,
            FollowersCount = followersCount,
            Tags = tags,
            Curricula = curricula,
            HubStats = new CourseHubStatsDto()
        };
    }
}
