$basePath = "d:\Project_SEP490\FHub-BE\services\profile-service\Profile.Application"
$dtoDir = "$basePath\DTOs"
$cmdDir = "$basePath\Features\Commands"
$queryDir = "$basePath\Features\Queries"

New-Item -ItemType Directory -Force -Path "$dtoDir\Profiles"
New-Item -ItemType Directory -Force -Path "$cmdDir\Profiles"
New-Item -ItemType Directory -Force -Path "$queryDir\Profiles"

# 1. DTOs
Set-Content -Path "$dtoDir\Profiles\ProfileDto.cs" -Value @"
namespace Profile.Application.DTOs.Profiles;

public class ProfileDto
{
    public long ProfileId { get; set; }
    public long UserId { get; set; }
    public string FullName { get; set; } = null!;
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public string? AvatarUrl { get; set; }
    public long? CampusId { get; set; }
    public long? MajorId { get; set; }
    public short? CurrentSemester { get; set; }
    public short? GraduationYear { get; set; }
    public string ProfileVisibility { get; set; } = "PUBLIC";
    public bool ShowVoteHistory { get; set; }
    public bool ShowContributionHistory { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ProfileLinkDto> Links { get; set; } = new();
}

public class ProfileLinkDto
{
    public long ProfileLinkId { get; set; }
    public string PlatformName { get; set; } = null!;
    public string Url { get; set; } = null!;
    public int DisplayOrder { get; set; }
}

public class UserPreferencesDto
{
    public string ProfileVisibility { get; set; } = "PUBLIC";
    public bool ShowVoteHistory { get; set; }
    public bool ShowContributionHistory { get; set; }
    public bool AllowSearchEngineIndexing { get; set; }
    public string? FeedPreferenceJson { get; set; }
}
"@

Set-Content -Path "$dtoDir\Profiles\ProfileRequests.cs" -Value @"
using System.ComponentModel.DataAnnotations;

namespace Profile.Application.DTOs.Profiles;

public class UpdateProfileRequest
{
    [MaxLength(150)]
    public string? DisplayName { get; set; }
    [MaxLength(1000)]
    public string? Bio { get; set; }
    [MaxLength(1000)]
    public string? AvatarUrl { get; set; }
    public long? CampusId { get; set; }
    public long? MajorId { get; set; }
    public short? CurrentSemester { get; set; }
    public short? GraduationYear { get; set; }
}

public class UpdateFeedPreferencesRequest
{
    public string ProfileVisibility { get; set; } = "PUBLIC";
    public bool ShowVoteHistory { get; set; }
    public bool ShowContributionHistory { get; set; }
    public bool AllowSearchEngineIndexing { get; set; }
    public string? FeedPreferenceJson { get; set; }
}
"@

# 2. Queries
Set-Content -Path "$queryDir\Profiles\GetPublicProfileQuery.cs" -Value @"
using MediatR;
using Profile.Application.DTOs.Profiles;
using Profile.Application.Interfaces;

namespace Profile.Application.Features.Queries.Profiles;

public record GetPublicProfileQuery(long UserId, long? RequesterUserId) : IRequest<ProfileDto>;

public class GetPublicProfileQueryHandler : IRequestHandler<GetPublicProfileQuery, ProfileDto>
{
    private readonly IUserProfileRepository _repo;
    public GetPublicProfileQueryHandler(IUserProfileRepository repo) { _repo = repo; }
    
    public async Task<ProfileDto> Handle(GetPublicProfileQuery request, CancellationToken cancellationToken)
    {
        var p = await _repo.GetByUserIdAsync(request.UserId, cancellationToken);
        if (p == null) throw new Exception("Profile not found"); // Will replace with proper NotFoundException
        
        // Map and check visibility rules
        return new ProfileDto {
            ProfileId = p.ProfileId,
            UserId = p.UserId,
            FullName = p.FullName,
            DisplayName = p.DisplayName,
            Bio = p.Bio,
            AvatarUrl = p.AvatarUrl,
            ProfileVisibility = p.ProfileVisibility,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        };
    }
}
"@
