using MediatR;
using Profile.Application.DTOs;
using Profile.Application.Interfaces;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Queries;

// 1. View Public Profile Detail
public record GetPublicProfileQuery(long TargetUserId, long? RequesterUserId) : IRequest<UserProfileDto>;

public class GetPublicProfileQueryHandler : IRequestHandler<GetPublicProfileQuery, UserProfileDto>
{
    private readonly IUserProfileRepository _repo;
    public GetPublicProfileQueryHandler(IUserProfileRepository repo) => _repo = repo;

    public async Task<UserProfileDto> Handle(GetPublicProfileQuery request, CancellationToken cancellationToken)
    {
        var profile = await _repo.GetByUserIdAsync(request.TargetUserId, cancellationToken);
        if (profile == null)
            throw new ProfileNotFoundException("UserProfile", request.TargetUserId);

        // System-wide business rule for profile visibility
        if (profile.ProfileVisibility == "PRIVATE" && request.TargetUserId != request.RequesterUserId)
        {
            throw new ProfileForbiddenException("This profile is private.");
        }

        return new UserProfileDto(
            profile.ProfileId,
            profile.UserId,
            profile.FullName,
            profile.DisplayName,
            profile.Bio,
            profile.AvatarUrl,
            profile.CampusId,
            profile.MajorId,
            profile.SpecializationId,
            profile.CurrentSemester,
            profile.GraduationYear,
            profile.ProfileVisibility,
            profile.ShowVoteHistory,
            profile.ShowContributionHistory,
            profile.AllowSearchEngineIndexing,
            profile.FeedPreferenceJson,
            new List<ProfileLinkDto>(), // Could load links if using GetByProfileIdWithDetailsAsync
            new List<MutedTagDto>()
        );
    }
}

// 2. View User Preferences Detail
public record GetUserPreferencesQuery(long UserId) : IRequest<UserPreferencesDto>;

public sealed record UserPreferencesDto(
    string ProfileVisibility,
    bool ShowVoteHistory,
    bool ShowContributionHistory,
    bool AllowSearchEngineIndexing,
    string? FeedPreferenceJson
);

public class GetUserPreferencesQueryHandler : IRequestHandler<GetUserPreferencesQuery, UserPreferencesDto>
{
    private readonly IUserProfileRepository _repo;
    public GetUserPreferencesQueryHandler(IUserProfileRepository repo) => _repo = repo;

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
