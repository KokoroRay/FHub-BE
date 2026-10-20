using MediatR;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Commands.Courses;

/// <summary>
/// Command: Sinh viên hủy theo dõi môn học (UC18.3 / WBS 16.6).
/// Idempotent: Nếu đang follow -> cập nhật UnfollowedAt = NOW(); nếu chưa follow hoặc đã unfollow -> giữ nguyên.
/// </summary>
public record UnfollowCourseCommand(
    long CourseId,
    long UserId
) : IRequest<CourseFollowResponse>;

public sealed class UnfollowCourseCommandHandler : IRequestHandler<UnfollowCourseCommand, CourseFollowResponse>
{
    private readonly ICourseNodeRepository _repository;

    public UnfollowCourseCommandHandler(ICourseNodeRepository repository)
    {
        _repository = repository;
    }

    public async Task<CourseFollowResponse> Handle(UnfollowCourseCommand request, CancellationToken cancellationToken)
    {
        if (request.CourseId <= 0)
            throw new ValidationException(nameof(request.CourseId), "ID môn học không hợp lệ.");

        if (request.UserId <= 0)
            throw new ValidationException(nameof(request.UserId), "ID người dùng không hợp lệ.");

        // 1. Kiểm tra môn học có tồn tại không
        var course = await _repository.GetByIdAsync(request.CourseId, cancellationToken);
        if (course == null)
            throw new NotFoundException(nameof(CourseNode), request.CourseId);

        // 2. Kiểm tra bản ghi Follower hiện tại
        var follower = await _repository.GetFollowerAsync(request.CourseId, request.UserId, cancellationToken);

        if (follower != null && follower.UnfollowedAt == null)
        {
            follower.UnfollowedAt = DateTime.UtcNow;
            await _repository.SaveChangesAsync(cancellationToken);
        }
        // Nếu follower == null hoặc UnfollowedAt != null -> Idempotent, không cần thao tác DB thêm

        // 3. Lấy số lượng người theo dõi còn lại
        var followersCount = await _repository.GetFollowersCountAsync(request.CourseId, cancellationToken);

        return new CourseFollowResponse
        {
            CourseId = request.CourseId,
            CourseCode = course.CourseCode,
            UserId = request.UserId,
            IsFollowing = false,
            FollowersCount = followersCount,
            Message = "You have unfollowed this Course Node." // MSG-29
        };
    }
}
