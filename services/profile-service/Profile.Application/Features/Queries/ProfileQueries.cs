using MediatR;
using Profile.Application.DTOs;
using Profile.Application.Interfaces;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Queries;

// Query xem chi tiết hồ sơ công khai của một người dùng (kèm RequesterUserId để kiểm tra quyền riêng tư)
public record GetPublicProfileQuery(long TargetUserId, long? RequesterUserId) : IRequest<UserProfileDto>;

// Handler xử lý truy vấn xem hồ sơ công khai
public class GetPublicProfileQueryHandler : IRequestHandler<GetPublicProfileQuery, UserProfileDto>
{
    private readonly IUserProfileRepository _repo;
    public GetPublicProfileQueryHandler(IUserProfileRepository repo) => _repo = repo;

    // Kiểm tra hồ sơ tồn tại, áp dụng quy tắc quyền riêng tư PRIVATE và trả về DTO không kèm MutedTags
    public async Task<UserProfileDto> Handle(GetPublicProfileQuery request, CancellationToken cancellationToken)
    {
        var profile = await _repo.GetByUserIdAsync(request.TargetUserId, cancellationToken);
        if (profile == null)
            throw new ProfileNotFoundException("UserProfile", request.TargetUserId);

        // Chặn người khác xem hồ sơ nếu chủ sở hữu đặt chế độ PRIVATE
        if (profile.ProfileVisibility == "PRIVATE" && request.TargetUserId != request.RequesterUserId)
        {
            throw new ProfileForbiddenException("This profile is private.");
        }

        // Tải thêm thông tin chi tiết (ProfileLinks) để trả về cho client
        var detailedProfile = await _repo.GetByProfileIdWithDetailsAsync(profile.ProfileId, cancellationToken) ?? profile;

        // Trả về hồ sơ công khai (ẩn danh sách MutedTags vì đây là dữ liệu riêng tư)
        return new UserProfileDto(
            detailedProfile.ProfileId,
            detailedProfile.UserId,
            detailedProfile.FullName,
            detailedProfile.DisplayName,
            detailedProfile.Bio,
            detailedProfile.AvatarUrl,
            detailedProfile.CampusId,
            detailedProfile.MajorId,
            detailedProfile.SpecializationId,
            detailedProfile.CurrentSemester,
            detailedProfile.GraduationYear,
            detailedProfile.ProfileVisibility,
            detailedProfile.ShowVoteHistory,
            detailedProfile.ShowContributionHistory,
            detailedProfile.AllowSearchEngineIndexing,
            detailedProfile.FeedPreferenceJson,
            detailedProfile.ProfileLinks?.Select(l => new ProfileLinkDto(l.ProfileLinkId, l.PlatformName, l.Url, l.DisplayOrder)).ToList() ?? new List<ProfileLinkDto>(),
            new List<MutedTagDto>()
        );
    }
}

// Query lấy thông tin cài đặt cá nhân (quyền riêng tư và cấu hình feed) của người dùng
public record GetUserPreferencesQuery(long UserId) : IRequest<UserPreferencesDto>;

// DTO chứa các tùy chọn quyền riêng tư và cấu hình feed của người dùng
public sealed record UserPreferencesDto(
    string ProfileVisibility,
    bool ShowVoteHistory,
    bool ShowContributionHistory,
    bool AllowSearchEngineIndexing,
    string? FeedPreferenceJson
);

// Handler xử lý truy vấn lấy cài đặt cá nhân của người dùng
public class GetUserPreferencesQueryHandler : IRequestHandler<GetUserPreferencesQuery, UserPreferencesDto>
{
    private readonly IUserProfileRepository _repo;
    public GetUserPreferencesQueryHandler(IUserProfileRepository repo) => _repo = repo;

    // Tìm hồ sơ theo UserId và trích xuất các trường cài đặt quyền riêng tư/feed
    public async Task<UserPreferencesDto> Handle(GetUserPreferencesQuery request, CancellationToken cancellationToken)
    {
        var profile = await _repo.GetByUserIdAsync(request.UserId, cancellationToken);
        if (profile == null)
            throw new ProfileNotFoundException("UserProfile", request.UserId);

        return new UserPreferencesDto(
            profile.ProfileVisibility,
            profile.ShowVoteHistory,
            profile.ShowContributionHistory,
            profile.AllowSearchEngineIndexing,
            profile.FeedPreferenceJson
        );
    }
}
