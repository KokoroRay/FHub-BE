namespace Profile.Application.DTOs;

// DTO trả về thông tin chi tiết đầy đủ của hồ sơ người dùng kèm liên kết và tag bị chặn
public sealed record UserProfileDto(
    long ProfileId,
    long UserId,
    string FullName,
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    long? CampusId,
    long? MajorId,
    long? SpecializationId,
    short? CurrentSemester,
    short? GraduationYear,
    string ProfileVisibility,
    bool ShowVoteHistory,
    bool ShowContributionHistory,
    bool AllowSearchEngineIndexing,
    string? FeedPreferenceJson,
    List<ProfileLinkDto> Links,
    List<MutedTagDto> MutedTags
);

// DTO đại diện cho một liên kết mạng xã hội trên hồ sơ người dùng
public sealed record ProfileLinkDto(
    long ProfileLinkId,
    string PlatformName,
    string Url,
    int DisplayOrder
);

// DTO đại diện cho một tag đã bị người dùng chặn trên feed
public sealed record MutedTagDto(
    long MutedTagId,
    long SemanticTagId,
    DateTime MutedAt
);

// DTO trả về trạng thái yêu cầu xuất dữ liệu cá nhân (GDPR Takeout)
public sealed record DataExportRequestDto(
    long DataExportRequestId,
    long ProfileId,
    string ExportFormat,
    string Status,
    string? ExportFileUrl,
    DateTime RequestedAt,
    DateTime? CompletedAt,
    DateTime? ExpiresAt
);
