$appDir = "d:\Project_SEP490\FHub-BE\services\profile-service\Profile.Application"
$apiDir = "d:\Project_SEP490\FHub-BE\services\profile-service\Profile.API"

# Create directories
New-Item -ItemType Directory -Force -Path "$appDir\DTOs\Profiles"
New-Item -ItemType Directory -Force -Path "$appDir\Features\Queries\Profiles"
New-Item -ItemType Directory -Force -Path "$appDir\Features\Commands\Profiles"
New-Item -ItemType Directory -Force -Path "$appDir\Features\Queries\Preferences"
New-Item -ItemType Directory -Force -Path "$appDir\Features\Commands\Preferences"
New-Item -ItemType Directory -Force -Path "$appDir\Features\Commands\MutedTags"
New-Item -ItemType Directory -Force -Path "$appDir\Features\Commands\Export"
New-Item -ItemType Directory -Force -Path "$apiDir\Controllers"

# 1. DTOs
Set-Content -Path "$appDir\DTOs\Profiles\ProfileDto.cs" -Value @"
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
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class UserPreferencesDto
{
    public string ProfileVisibility { get; set; } = "PUBLIC";
    public bool ShowVoteHistory { get; set; }
    public bool ShowContributionHistory { get; set; }
    public bool AllowSearchEngineIndexing { get; set; }
    public string? FeedPreferenceJson { get; set; }
}

public class UpdateProfileRequest
{
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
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

# 2. GetPublicProfileQuery
Set-Content -Path "$appDir\Features\Queries\Profiles\GetPublicProfileQuery.cs" -Value @"
using MediatR;
using Profile.Application.DTOs.Profiles;
using Profile.Application.Interfaces;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Queries.Profiles;

public record GetPublicProfileQuery(long TargetUserId, long? RequesterUserId) : IRequest<ProfileDto>;

public class GetPublicProfileQueryHandler : IRequestHandler<GetPublicProfileQuery, ProfileDto>
{
    private readonly IUserProfileRepository _repo;
    public GetPublicProfileQueryHandler(IUserProfileRepository repo) { _repo = repo; }
    
    public async Task<ProfileDto> Handle(GetPublicProfileQuery request, CancellationToken cancellationToken)
    {
        var p = await _repo.GetByUserIdAsync(request.TargetUserId, cancellationToken);
        if (p == null) throw new ProfileNotFoundException("UserProfile", request.TargetUserId);
        
        // Theo requirement: "Không tự đặt rule PRIVATE thì trả limited. Dựa vào Authorization."
        // System Auth/Business Rule should handle. We just map everything it's allowed to map.
        
        return new ProfileDto {
            ProfileId = p.ProfileId,
            UserId = p.UserId,
            FullName = p.FullName,
            DisplayName = p.DisplayName,
            Bio = p.Bio,
            AvatarUrl = p.AvatarUrl,
            CampusId = p.CampusId,
            MajorId = p.MajorId,
            CurrentSemester = p.CurrentSemester,
            GraduationYear = p.GraduationYear,
            ProfileVisibility = p.ProfileVisibility,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        };
    }
}
"@

# 3. UpdateProfileCommand
Set-Content -Path "$appDir\Features\Commands\Profiles\UpdateProfileCommand.cs" -Value @"
using MediatR;
using Profile.Application.DTOs.Profiles;
using Profile.Application.Interfaces;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Commands.Profiles;

public record UpdateProfileCommand(
    long UserId,
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    long? CampusId,
    long? MajorId,
    short? CurrentSemester,
    short? GraduationYear
) : IRequest<ProfileDto>;

public class UpdateProfileCommandHandler : IRequestHandler<UpdateProfileCommand, ProfileDto>
{
    private readonly IUserProfileRepository _repo;
    public UpdateProfileCommandHandler(IUserProfileRepository repo) { _repo = repo; }
    
    public async Task<ProfileDto> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        var p = await _repo.GetByUserIdAsync(request.UserId, cancellationToken);
        if (p == null) throw new ProfileNotFoundException("UserProfile", request.UserId);
        
        p.DisplayName = request.DisplayName;
        p.Bio = request.Bio;
        p.AvatarUrl = request.AvatarUrl;
        p.CampusId = request.CampusId;
        p.MajorId = request.MajorId;
        p.CurrentSemester = request.CurrentSemester;
        p.GraduationYear = request.GraduationYear;

        await _repo.SaveChangesAsync(cancellationToken);
        
        return new ProfileDto {
            ProfileId = p.ProfileId,
            UserId = p.UserId,
            FullName = p.FullName,
            DisplayName = p.DisplayName,
            Bio = p.Bio,
            AvatarUrl = p.AvatarUrl,
            CampusId = p.CampusId,
            MajorId = p.MajorId,
            CurrentSemester = p.CurrentSemester,
            GraduationYear = p.GraduationYear,
            ProfileVisibility = p.ProfileVisibility,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        };
    }
}
"@

# 4. GetUserPreferencesQuery
Set-Content -Path "$appDir\Features\Queries\Preferences\GetUserPreferencesQuery.cs" -Value @"
using MediatR;
using Profile.Application.DTOs.Profiles;
using Profile.Application.Interfaces;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Queries.Preferences;

public record GetUserPreferencesQuery(long UserId) : IRequest<UserPreferencesDto>;

public class GetUserPreferencesQueryHandler : IRequestHandler<GetUserPreferencesQuery, UserPreferencesDto>
{
    private readonly IUserProfileRepository _repo;
    public GetUserPreferencesQueryHandler(IUserProfileRepository repo) { _repo = repo; }
    
    public async Task<UserPreferencesDto> Handle(GetUserPreferencesQuery request, CancellationToken cancellationToken)
    {
        var p = await _repo.GetByUserIdAsync(request.UserId, cancellationToken);
        if (p == null) throw new ProfileNotFoundException("UserProfile", request.UserId);
        
        return new UserPreferencesDto {
            ProfileVisibility = p.ProfileVisibility,
            ShowVoteHistory = p.ShowVoteHistory,
            ShowContributionHistory = p.ShowContributionHistory,
            AllowSearchEngineIndexing = p.AllowSearchEngineIndexing,
            FeedPreferenceJson = p.FeedPreferenceJson
        };
    }
}
"@

# 5. UpdateFeedPreferencesCommand
Set-Content -Path "$appDir\Features\Commands\Preferences\UpdateFeedPreferencesCommand.cs" -Value @"
using MediatR;
using Profile.Application.DTOs.Profiles;
using Profile.Application.Interfaces;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Commands.Preferences;

public record UpdateFeedPreferencesCommand(
    long UserId,
    string ProfileVisibility,
    bool ShowVoteHistory,
    bool ShowContributionHistory,
    bool AllowSearchEngineIndexing,
    string? FeedPreferenceJson
) : IRequest<UserPreferencesDto>;

public class UpdateFeedPreferencesCommandHandler : IRequestHandler<UpdateFeedPreferencesCommand, UserPreferencesDto>
{
    private readonly IUserProfileRepository _repo;
    public UpdateFeedPreferencesCommandHandler(IUserProfileRepository repo) { _repo = repo; }
    
    public async Task<UserPreferencesDto> Handle(UpdateFeedPreferencesCommand request, CancellationToken cancellationToken)
    {
        var p = await _repo.GetByUserIdAsync(request.UserId, cancellationToken);
        if (p == null) throw new ProfileNotFoundException("UserProfile", request.UserId);
        
        p.ProfileVisibility = request.ProfileVisibility;
        p.ShowVoteHistory = request.ShowVoteHistory;
        p.ShowContributionHistory = request.ShowContributionHistory;
        p.AllowSearchEngineIndexing = request.AllowSearchEngineIndexing;
        p.FeedPreferenceJson = request.FeedPreferenceJson;

        await _repo.SaveChangesAsync(cancellationToken);
        
        return new UserPreferencesDto {
            ProfileVisibility = p.ProfileVisibility,
            ShowVoteHistory = p.ShowVoteHistory,
            ShowContributionHistory = p.ShowContributionHistory,
            AllowSearchEngineIndexing = p.AllowSearchEngineIndexing,
            FeedPreferenceJson = p.FeedPreferenceJson
        };
    }
}
"@

# 6. RequestDataExportCommand
Set-Content -Path "$appDir\Features\Commands\Export\RequestDataExportCommand.cs" -Value @"
using MediatR;
using Profile.Application.Interfaces;
using Profile.Domain.Entities;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Commands.Export;

public record RequestDataExportCommand(long UserId, string ExportFormat = "JSON") : IRequest<long>;

public class RequestDataExportCommandHandler : IRequestHandler<RequestDataExportCommand, long>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IDataExportRequestRepository _exportRepo;
    
    public RequestDataExportCommandHandler(IUserProfileRepository profileRepo, IDataExportRequestRepository exportRepo) 
    { 
        _profileRepo = profileRepo;
        _exportRepo = exportRepo;
    }
    
    public async Task<long> Handle(RequestDataExportCommand request, CancellationToken cancellationToken)
    {
        var p = await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken);
        if (p == null) throw new ProfileNotFoundException("UserProfile", request.UserId);
        
        var pending = await _exportRepo.GetPendingByProfileIdAsync(p.ProfileId, cancellationToken);
        if (pending != null) throw new ProfileConflictException("A data export request is already pending.");

        var export = new DataExportRequest
        {
            ProfileId = p.ProfileId,
            ExportFormat = request.ExportFormat,
            Status = "PENDING",
            RequestedAt = DateTime.UtcNow
        };

        await _exportRepo.AddAsync(export, cancellationToken);
        await _exportRepo.SaveChangesAsync(cancellationToken);
        
        return export.DataExportRequestId;
    }
}
"@

# 7. AddMutedTagCommand
Set-Content -Path "$appDir\Features\Commands\MutedTags\AddMutedTagCommand.cs" -Value @"
using MediatR;
using Profile.Application.Interfaces;
using Profile.Domain.Entities;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Commands.MutedTags;

public record AddMutedTagCommand(long UserId, long SemanticTagId) : IRequest<long>;

public class AddMutedTagCommandHandler : IRequestHandler<AddMutedTagCommand, long>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMutedTagRepository _mutedTagRepo;
    
    public AddMutedTagCommandHandler(IUserProfileRepository profileRepo, IMutedTagRepository mutedTagRepo) 
    { 
        _profileRepo = profileRepo;
        _mutedTagRepo = mutedTagRepo;
    }
    
    public async Task<long> Handle(AddMutedTagCommand request, CancellationToken cancellationToken)
    {
        var p = await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken);
        if (p == null) throw new ProfileNotFoundException("UserProfile", request.UserId);
        
        var existing = await _mutedTagRepo.GetAsync(p.ProfileId, request.SemanticTagId, cancellationToken);
        if (existing != null) throw new ProfileConflictException("Tag is already muted.");

        var mutedTag = new MutedTag
        {
            ProfileId = p.ProfileId,
            SemanticTagId = request.SemanticTagId,
            MutedAt = DateTime.UtcNow
        };

        await _mutedTagRepo.AddAsync(mutedTag, cancellationToken);
        await _mutedTagRepo.SaveChangesAsync(cancellationToken);
        
        return mutedTag.MutedTagId;
    }
}
"@

# 8. RemoveMutedTagCommand
Set-Content -Path "$appDir\Features\Commands\MutedTags\RemoveMutedTagCommand.cs" -Value @"
using MediatR;
using Profile.Application.Interfaces;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Commands.MutedTags;

public record RemoveMutedTagCommand(long UserId, long SemanticTagId) : IRequest;

public class RemoveMutedTagCommandHandler : IRequestHandler<RemoveMutedTagCommand>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMutedTagRepository _mutedTagRepo;
    
    public RemoveMutedTagCommandHandler(IUserProfileRepository profileRepo, IMutedTagRepository mutedTagRepo) 
    { 
        _profileRepo = profileRepo;
        _mutedTagRepo = mutedTagRepo;
    }
    
    public async Task Handle(RemoveMutedTagCommand request, CancellationToken cancellationToken)
    {
        var p = await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken);
        if (p == null) throw new ProfileNotFoundException("UserProfile", request.UserId);
        
        var existing = await _mutedTagRepo.GetAsync(p.ProfileId, request.SemanticTagId, cancellationToken);
        if (existing == null) throw new ProfileNotFoundException("MutedTag", request.SemanticTagId);

        _mutedTagRepo.Remove(existing);
        await _mutedTagRepo.SaveChangesAsync(cancellationToken);
    }
}
"@
