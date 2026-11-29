using AutoMapper;
using MediatR;
using Profile.Application.DTOs;
using Profile.Application.Interfaces;
using Profile.Domain.Entities;
using Profile.Domain.Exceptions;

namespace Profile.Application.Features.Commands;

// Command cập nhật thông tin cá nhân (tên hiển thị, bio, avatar và đồng bộ danh sách liên kết)
public sealed record UpdatePersonalInfoCommand(
    long UserId,
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    List<LinkRequest> Links
) : IRequest<UserProfileDto>;

// Dữ liệu một liên kết mạng xã hội gửi kèm trong UpdatePersonalInfoCommand
public sealed record LinkRequest(string PlatformName, string Url, int DisplayOrder);

// Handler xử lý cập nhật thông tin cá nhân và thay thế toàn bộ danh sách ProfileLinks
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

    // Tìm hồ sơ, cập nhật thông tin cơ bản, đồng bộ lại danh sách link và trả về DTO đầy đủ
    public async Task<UserProfileDto> Handle(UpdatePersonalInfoCommand request, CancellationToken cancellationToken)
    {
        var profile = await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", request.UserId);

        // Cập nhật thông tin cơ bản (đồng bộ cả FullName khi có DisplayName hợp lệ)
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

        // Đồng bộ ProfileLinks: xóa toàn bộ link cũ và lưu trước để tránh xung đột unique key
        var existingLinks = await _linkRepo.GetByProfileIdAsync(profile.ProfileId, cancellationToken);
        _linkRepo.RemoveRange(existingLinks);
        await _profileRepo.SaveChangesAsync(cancellationToken);

        // Thêm lại danh sách liên kết mới theo thứ tự hiển thị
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

        // Tải lại hồ sơ kèm các collection liên quan để ánh xạ sang DTO
        var updated = await _profileRepo.GetByProfileIdWithDetailsAsync(profile.ProfileId, cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", profile.ProfileId);

        return _mapper.Map<UserProfileDto>(updated);
    }
}

// Command cập nhật thông tin học thuật (cơ sở, ngành học, chuyên ngành, học kỳ, năm tốt nghiệp)
public sealed record UpdateAcademicInfoCommand(
    long UserId,
    long? CampusId,
    long? MajorId,
    long? SpecializationId,
    short? CurrentSemester,
    short? GraduationYear
) : IRequest<UserProfileDto>;

// Handler xử lý cập nhật thông tin học thuật của người dùng
public sealed class UpdateAcademicInfoHandler : IRequestHandler<UpdateAcademicInfoCommand, UserProfileDto>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMapper _mapper;

    public UpdateAcademicInfoHandler(IUserProfileRepository profileRepo, IMapper mapper)
    {
        _profileRepo = profileRepo;
        _mapper = mapper;
    }

    // Tải hồ sơ chi tiết, gán các trường học thuật mới và lưu xuống cơ sở dữ liệu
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

// Command cập nhật cấu hình cá nhân hóa feed dưới dạng chuỗi JSON
public sealed record UpdateFeedPreferencesCommand(
    long UserId,
    string FeedPreferenceJson
) : IRequest<UserProfileDto>;

// Handler xử lý lưu cấu hình thuật toán feed cho người dùng
public sealed class UpdateFeedPreferencesHandler : IRequestHandler<UpdateFeedPreferencesCommand, UserProfileDto>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMapper _mapper;

    public UpdateFeedPreferencesHandler(IUserProfileRepository profileRepo, IMapper mapper)
    {
        _profileRepo = profileRepo;
        _mapper = mapper;
    }

    // Tìm hồ sơ, cập nhật FeedPreferenceJson và trả về hồ sơ sau khi lưu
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

// Command cập nhật cài đặt quyền riêng tư (chế độ hiển thị, lập chỉ mục tìm kiếm, hiển thị lịch sử)
public sealed record UpdatePrivacySettingsCommand(
    long UserId,
    string ProfileVisibility,
    bool AllowSearchEngineIndexing,
    bool ShowVoteHistory,
    bool ShowContributionHistory
) : IRequest<UserProfileDto>;

// Handler xử lý cập nhật cài đặt quyền riêng tư của hồ sơ
public sealed class UpdatePrivacySettingsHandler : IRequestHandler<UpdatePrivacySettingsCommand, UserProfileDto>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMapper _mapper;

    // Danh sách các giá trị ProfileVisibility hợp lệ
    private static readonly HashSet<string> _allowedVisibilities =
        new(StringComparer.OrdinalIgnoreCase) { "PUBLIC", "CONNECTIONS_ONLY", "PRIVATE" };

    public UpdatePrivacySettingsHandler(IUserProfileRepository profileRepo, IMapper mapper)
    {
        _profileRepo = profileRepo;
        _mapper = mapper;
    }

    // Kiểm tra giá trị hiển thị hợp lệ, chuẩn hóa chữ hoa và cập nhật cài đặt quyền riêng tư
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

// Command thêm một SemanticTag vào danh sách bị chặn trên feed (trả về 409 nếu đã tồn tại)
public sealed record AddMutedTagCommand(long UserId, long SemanticTagId) : IRequest<MutedTagDto>;

// Handler xử lý thêm tag bị chặn cho người dùng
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

    // Kiểm tra hồ sơ tồn tại, chống trùng lặp tag và lưu bản ghi MutedTag mới
    public async Task<MutedTagDto> Handle(AddMutedTagCommand request, CancellationToken cancellationToken)
    {
        var profile = await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", request.UserId);

        // Kiểm tra tag đã bị chặn trước đó hay chưa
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

// Command gỡ bỏ một SemanticTag khỏi danh sách bị chặn
public sealed record RemoveMutedTagCommand(long UserId, long SemanticTagId) : IRequest;

// Handler xử lý xóa tag bị chặn của người dùng
public sealed class RemoveMutedTagHandler : IRequestHandler<RemoveMutedTagCommand>
{
    private readonly IUserProfileRepository _profileRepo;
    private readonly IMutedTagRepository _mutedTagRepo;

    public RemoveMutedTagHandler(IUserProfileRepository profileRepo, IMutedTagRepository mutedTagRepo)
    {
        _profileRepo = profileRepo;
        _mutedTagRepo = mutedTagRepo;
    }

    // Tìm bản ghi MutedTag theo hồ sơ và SemanticTagId rồi xóa khỏi DB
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

// Command khởi tạo yêu cầu xuất dữ liệu cá nhân (GDPR Takeout, trạng thái ban đầu PENDING)
public sealed record CreateDataExportRequestCommand(
    long UserId,
    string ExportFormat
) : IRequest<DataExportRequestDto>;

// Handler xử lý tạo yêu cầu xuất dữ liệu cá nhân (chặn trùng lặp khi đang có yêu cầu PENDING)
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

    // Kiểm tra yêu cầu PENDING hiện tại, tạo yêu cầu xuất dữ liệu mới có hạn 7 ngày và lưu DB
    public async Task<DataExportRequestDto> Handle(CreateDataExportRequestCommand request, CancellationToken cancellationToken)
    {
        var profile = await _profileRepo.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new ProfileNotFoundException("UserProfile", request.UserId);

        // Chỉ cho phép 1 yêu cầu PENDING tại một thời điểm để tránh spam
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
