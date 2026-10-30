using MediatR;
using Taxonomy.Application.DTOs.Courses;
using Taxonomy.Application.Interfaces;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;

namespace Taxonomy.Application.Features.Commands.Courses;

/// <summary>
/// Command: Sinh viên theo dõi môn học (UC18.3 / WBS 16.6).
/// Idempotent & Reactivate: Nếu chưa follow -> tạo mới; nếu đã từng unfollow -> gán UnfollowedAt = null; nếu đang follow -> giữ nguyên.
/// </summary>
public record FollowCourseCommand(
    long CourseId,
    long UserId
) : IRequest<CourseFollowResponse>;

public sealed class FollowCourseCommandHandler : IRequestHandler<FollowCourseCommand, CourseFollowResponse>
{
    private readonly ICourseNodeRepository _repository;

    public FollowCourseCommandHandler(ICourseNodeRepository repository)
    {
        _repository = repository;
    }

    public async Task<CourseFollowResponse> Handle(FollowCourseCommand request, CancellationToken cancellationToken)
    {
        if (request.CourseId <= 0)
            throw new ValidationException(nameof(request.CourseId), "ID môn học không hợp lệ.");

        if (request.UserId <= 0)
            throw new ValidationException(nameof(request.UserId), "ID người dùng không hợp lệ.");

        // 1. Kiểm tra môn học có tồn tại và đang hoạt động không
        var course = await _repository.GetByIdAsync(request.CourseId, cancellationToken);
        if (course == null || !course.IsActive)
            throw new NotFoundException(nameof(CourseNode), request.CourseId);

        // 2. Kiểm tra bản ghi Follower hiện tại
        var follower = await _repository.GetFollowerAsync(request.CourseId, request.UserId, cancellationToken);

        if (follower == null)
        {
            // Trường hợp 1: Chưa từng theo dõi -> Thêm bản ghi mới
            follower = new CourseFollower
            {
                CourseId = request.CourseId,
                UserId = request.UserId,
                FollowedAt = DateTime.UtcNow,
                UnfollowedAt = null
            };
            await _repository.AddFollowerAsync(follower, cancellationToken);
            await _repository.SaveChangesAsync(cancellationToken);
        }
        else if (follower.UnfollowedAt != null)
        {
            // Trường hợp 2: Đã từng theo dõi nhưng trước đó đã unfollow -> Tái kích hoạt (Reactivate)
            follower.UnfollowedAt = null;
            follower.FollowedAt = DateTime.UtcNow;
            await _repository.SaveChangesAsync(cancellationToken);
        }
        // Trường hợp 3: Đang theo dõi rồi -> Idempotent, không cần thao tác DB thêm

        // 3. Lấy số lượng người theo dõi hiện tại
        var followersCount = await _repository.GetFollowersCountAsync(request.CourseId, cancellationToken);

        return new CourseFollowResponse
        {
            CourseId = request.CourseId,
            CourseCode = course.CourseCode,
            UserId = request.UserId,
            IsFollowing = true,
            FollowersCount = followersCount,
            Message = "You are now following this Course Node." // MSG-28
        };
    }
}
