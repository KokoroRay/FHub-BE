using AutoMapper;
using MediatR;
using Profile.Application.DTOs;
using Profile.Application.Interfaces;
using Profile.Domain.Entities;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Commands;

// ══════════════════════════════════════════════════════════════════════════════
// 1. Update Personal Information (Bio, Links, DisplayName, AvatarUrl)
// PUT /api/profiles/me/personal-info
// ══════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Cập nhật thông tin cá nhân: tên hiển thị, bio, avatar và danh sách liên kết mạng xã hội.
/// Links sẽ được đồng bộ hoàn toàn (upsert + xóa các link không còn trong list mới).
/// </summary>
public sealed record UpdatePersonalInfoCommand(
    long UserId,
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    List<LinkRequest> Links
) : IRequest<UserProfileDto>;

public sealed record LinkRequest(string PlatformName, string Url, int DisplayOrder);

public sealed class UpdatePersonalInfoHandler : IRequestHandler<UpdatePersonalInfoCommand, UserProfileDto>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IProfileLinkRepository _linkRepo;
    private readonly IMapper _mapper;

    public UpdatePersonalInfoHandler(
        IUserProfileRepository profileRepo,
        IProfileLinkRepository linkRepo,
        IMapper mapper)
    {
        _profileRepo = profileRepo;
        _linkRepo = linkRepo;
        _mapper = mapper;
    }

    public async Task<UserProfileDto> Handle(UpdatePersonalInfoCommand request, CancellationToken cancellationToken)
    {
        var profile = await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", request.UserId);

        // Cập nhật thông tin cơ bản
        var resolvedName = !string.IsNullOrWhiteSpace(request.DisplayName) ? request.DisplayName.Trim() : null;
        if (!string.IsNullOrWhiteSpace(resolvedName))
        {
            profile.DisplayName = resolvedName;
            profile.FullName = resolvedName;
        }
        else
        {
            profile.DisplayName = request.DisplayName;
        }
        profile.Bio = request.Bio;
        profile.AvatarUrl = request.AvatarUrl;
        profile.UpdatedAt = DateTime.UtcNow;

        // Đồng bộ ProfileLinks: xóa cũ, thêm mới
        var existingLinks = await _linkRepo.GetByProfileIdAsync(profile.ProfileId, cancellationToken);
        _linkRepo.RemoveRange(existingLinks);
        await _profileRepo.SaveChangesAsync(cancellationToken);

        foreach (var (i, link) in request.Links.Select((l, i) => (i, l)))
        {
            await _linkRepo.AddAsync(new ProfileLink
            {
                ProfileId = profile.ProfileId,
                PlatformName = link.PlatformName.Trim(),
                Url = link.Url.Trim(),
                DisplayOrder = link.DisplayOrder == 0 ? i + 1 : link.DisplayOrder,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }, cancellationToken);
        }

        await _profileRepo.SaveChangesAsync(cancellationToken);

        // Reload đầy đủ để trả DTO
        var updated = await _profileRepo.GetByProfileIdWithDetailsAsync(profile.ProfileId, cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", profile.ProfileId);

        return _mapper.Map<UserProfileDto>(updated);
    }
}

// ══════════════════════════════════════════════════════════════════════════════
// 2. Update Academic Information (Campus, Major, Semester, Graduation Year)
// PUT /api/profiles/me/academic-info
// ══════════════════════════════════════════════════════════════════════════════

/// <summary>Cập nhật thông tin học thuật: campus, ngành học, chuyên ngành, học kỳ hiện tại, năm tốt nghiệp.</summary>
public sealed record UpdateAcademicInfoCommand(
    long UserId,
    long? CampusId,
    long? MajorId,
    long? SpecializationId,
    short? CurrentSemester,
    short? GraduationYear
) : IRequest<UserProfileDto>;

public sealed class UpdateAcademicInfoHandler : IRequestHandler<UpdateAcademicInfoCommand, UserProfileDto>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMapper _mapper;

    public UpdateAcademicInfoHandler(IUserProfileRepository profileRepo, IMapper mapper)
    {
        _profileRepo = profileRepo;
        _mapper = mapper;
    }

    public async Task<UserProfileDto> Handle(UpdateAcademicInfoCommand request, CancellationToken cancellationToken)
    {
        var profile = await _profileRepo.GetByProfileIdWithDetailsAsync(
            (await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken)
                ?? throw new ProfileNotFoundException("UserProfile", request.UserId)).ProfileId,
            cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", request.UserId);

        profile.CampusId = request.CampusId;
        profile.MajorId = request.MajorId;
        profile.SpecializationId = request.SpecializationId;
        profile.CurrentSemester = request.CurrentSemester;
        profile.GraduationYear = request.GraduationYear;
        profile.UpdatedAt = DateTime.UtcNow;

        await _profileRepo.SaveChangesAsync(cancellationToken);
        return _mapper.Map<UserProfileDto>(profile);
    }
}

// ══════════════════════════════════════════════════════════════════════════════
// 3. Update Feed Tuning Preferences
// PUT /api/profiles/me/feed-preferences
// ══════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Lưu cấu hình cá nhân hóa feed dưới dạng JSON tự do.
/// Frontend gửi JSON tùy ý (ví dụ: weights cho các loại nội dung).
/// </summary>
public sealed record UpdateFeedPreferencesCommand(
    long UserId,
    string FeedPreferenceJson
) : IRequest<UserProfileDto>;

public sealed class UpdateFeedPreferencesHandler : IRequestHandler<UpdateFeedPreferencesCommand, UserProfileDto>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMapper _mapper;

    public UpdateFeedPreferencesHandler(IUserProfileRepository profileRepo, IMapper mapper)
    {
        _profileRepo = profileRepo;
        _mapper = mapper;
    }

    public async Task<UserProfileDto> Handle(UpdateFeedPreferencesCommand request, CancellationToken cancellationToken)
    {
        var profile = await _profileRepo.GetByProfileIdWithDetailsAsync(
            (await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken)
                ?? throw new ProfileNotFoundException("UserProfile", request.UserId)).ProfileId,
            cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", request.UserId);

        profile.FeedPreferenceJson = request.FeedPreferenceJson;
        profile.UpdatedAt = DateTime.UtcNow;

        await _profileRepo.SaveChangesAsync(cancellationToken);
        return _mapper.Map<UserProfileDto>(profile);
    }
}

// ══════════════════════════════════════════════════════════════════════════════
// 4. Update Search Engine & Privacy Settings
// PUT /api/profiles/me/privacy-settings
// ══════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Cập nhật cài đặt quyền riêng tư:
/// - ProfileVisibility: PUBLIC / CONNECTIONS_ONLY / PRIVATE
/// - AllowSearchEngineIndexing: cho phép công cụ tìm kiếm đánh chỉ mục hồ sơ
/// - ShowVoteHistory / ShowContributionHistory: hiển thị lịch sử hoạt động
/// </summary>
public sealed record UpdatePrivacySettingsCommand(
    long UserId,
    string ProfileVisibility,
    bool AllowSearchEngineIndexing,
    bool ShowVoteHistory,
    bool ShowContributionHistory
) : IRequest<UserProfileDto>;

public sealed class UpdatePrivacySettingsHandler : IRequestHandler<UpdatePrivacySettingsCommand, UserProfileDto>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMapper _mapper;

    private static readonly HashSet<string> _allowedVisibilities =
        new(StringComparer.OrdinalIgnoreCase) { "PUBLIC", "CONNECTIONS_ONLY", "PRIVATE" };

    public UpdatePrivacySettingsHandler(IUserProfileRepository profileRepo, IMapper mapper)
    {
        _profileRepo = profileRepo;
        _mapper = mapper;
    }

    public async Task<UserProfileDto> Handle(UpdatePrivacySettingsCommand request, CancellationToken cancellationToken)
    {
        if (!_allowedVisibilities.Contains(request.ProfileVisibility))
            throw new ArgumentException(
                $"ProfileVisibility must be one of: {string.Join(", ", _allowedVisibilities)}.",
                nameof(request.ProfileVisibility));

        var profile = await _profileRepo.GetByProfileIdWithDetailsAsync(
            (await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken)
                ?? throw new ProfileNotFoundException("UserProfile", request.UserId)).ProfileId,
            cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", request.UserId);

        profile.ProfileVisibility = request.ProfileVisibility.ToUpperInvariant();
        profile.AllowSearchEngineIndexing = request.AllowSearchEngineIndexing;
        profile.ShowVoteHistory = request.ShowVoteHistory;
        profile.ShowContributionHistory = request.ShowContributionHistory;
        profile.UpdatedAt = DateTime.UtcNow;

        await _profileRepo.SaveChangesAsync(cancellationToken);
        return _mapper.Map<UserProfileDto>(profile);
    }
}

// ══════════════════════════════════════════════════════════════════════════════
// 5a. Add Muted Tag
// POST /api/profiles/me/muted-tags
// ══════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Thêm một SemanticTag vào danh sách bị chặn (Muted).
/// Người dùng sẽ không thấy nội dung có tag này trên feed.
/// Trả về 409 nếu tag đã bị muted trước đó.
/// </summary>
public sealed record AddMutedTagCommand(long UserId, long SemanticTagId) : IRequest<MutedTagDto>;

public sealed class AddMutedTagHandler : IRequestHandler<AddMutedTagCommand, MutedTagDto>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMutedTagRepository _mutedTagRepo;
    private readonly IMapper _mapper;

    public AddMutedTagHandler(
        IUserProfileRepository profileRepo,
        IMutedTagRepository mutedTagRepo,
        IMapper mapper)
    {
        _profileRepo = profileRepo;
        _mutedTagRepo = mutedTagRepo;
        _mapper = mapper;
    }

    public async Task<MutedTagDto> Handle(AddMutedTagCommand request, CancellationToken cancellationToken)
    {
        var profile = await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", request.UserId);

        // Kiểm tra trùng lặp
        var existing = await _mutedTagRepo.GetAsync(profile.ProfileId, request.SemanticTagId, cancellationToken);
        if (existing is not null)
            throw new ProfileConflictException(
                $"SemanticTag '{request.SemanticTagId}' is already muted for this profile.");

        var mutedTag = new MutedTag
        {
            ProfileId = profile.ProfileId,
            SemanticTagId = request.SemanticTagId,
            MutedAt = DateTime.UtcNow
        };

        await _mutedTagRepo.AddAsync(mutedTag, cancellationToken);
        await _mutedTagRepo.SaveChangesAsync(cancellationToken);

        return _mapper.Map<MutedTagDto>(mutedTag);
    }
}

// ══════════════════════════════════════════════════════════════════════════════
// 5b. Remove Muted Tag
// DELETE /api/profiles/me/muted-tags/{semanticTagId}
// ══════════════════════════════════════════════════════════════════════════════

/// <summary>Gỡ bỏ một SemanticTag ra khỏi danh sách bị chặn.</summary>
public sealed record RemoveMutedTagCommand(long UserId, long SemanticTagId) : IRequest;

public sealed class RemoveMutedTagHandler : IRequestHandler<RemoveMutedTagCommand>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMutedTagRepository _mutedTagRepo;

    public RemoveMutedTagHandler(IUserProfileRepository profileRepo, IMutedTagRepository mutedTagRepo)
    {
        _profileRepo = profileRepo;
        _mutedTagRepo = mutedTagRepo;
    }

    public async Task Handle(RemoveMutedTagCommand request, CancellationToken cancellationToken)
    {
        var profile = await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", request.UserId);

        var mutedTag = await _mutedTagRepo.GetAsync(profile.ProfileId, request.SemanticTagId, cancellationToken)
            ?? throw new ProfileNotFoundException("MutedTag", request.SemanticTagId);

        _mutedTagRepo.Remove(mutedTag);
        await _mutedTagRepo.SaveChangesAsync(cancellationToken);
    }
}

// ══════════════════════════════════════════════════════════════════════════════
// 6. Export Personal Data (Takeout)
// POST /api/profiles/me/data-export
// ══════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Khởi tạo yêu cầu xuất dữ liệu cá nhân (GDPR Takeout).
/// Trạng thái ban đầu là PENDING. Job xử lý nền sẽ tạo file và cập nhật URL.
/// Trả về 409 nếu đang có yêu cầu PENDING chưa xử lý xong.
/// </summary>
public sealed record CreateDataExportRequestCommand(
    long UserId,
    string ExportFormat
) : IRequest<DataExportRequestDto>;

public sealed class CreateDataExportRequestHandler : IRequestHandler<CreateDataExportRequestCommand, DataExportRequestDto>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IDataExportRequestRepository _exportRepo;
    private readonly IMapper _mapper;

    public CreateDataExportRequestHandler(
        IUserProfileRepository profileRepo,
        IDataExportRequestRepository exportRepo,
        IMapper mapper)
    {
        _profileRepo = profileRepo;
        _exportRepo = exportRepo;
        _mapper = mapper;
    }

    public async Task<DataExportRequestDto> Handle(CreateDataExportRequestCommand request, CancellationToken cancellationToken)
    {
        var profile = await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", request.UserId);

        // Chỉ cho phép 1 yêu cầu PENDING tại một thời điểm
        var pending = await _exportRepo.GetPendingByProfileIdAsync(profile.ProfileId, cancellationToken);
        if (pending is not null)
            throw new ProfileConflictException(
                "A data export request is already pending. Please wait for it to complete before requesting a new one.");

        var exportRequest = new DataExportRequest
        {
            ProfileId = profile.ProfileId,
            ExportFormat = request.ExportFormat.ToUpperInvariant(),
            Status = "PENDING",
            RequestedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        await _exportRepo.AddAsync(exportRequest, cancellationToken);
        await _exportRepo.SaveChangesAsync(cancellationToken);

        return _mapper.Map<DataExportRequestDto>(exportRequest);
    }
}
