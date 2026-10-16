// ╔══════════════════════════════════════════════════════════════════════════════╗
// ║  PROFILE SERVICE — DATA TRANSFER OBJECTS (DTOs)                             ║
// ║  Tầng: Application Layer                                                    ║
// ║  Mục đích: Định nghĩa các object chứa dữ liệu trả về cho API Controller.    ║
// ║            Giúp tách biệt cấu trúc Database (Domain Entities) khỏi          ║
// ║            cấu trúc Response trả về cho Frontend.                           ║
// ╚══════════════════════════════════════════════════════════════════════════════╝
namespace Profile.Application.DTOs;

// ─── UserProfile DTOs ─────────────────────────────────────────────────────────

/// <summary>Chi tiết đầy đủ hồ sơ người dùng.</summary>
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

// ─── ProfileLink DTOs ─────────────────────────────────────────────────────────

public sealed record ProfileLinkDto(
    long ProfileLinkId,
    string PlatformName,
    string Url,
    int DisplayOrder
);

// ─── MutedTag DTOs ────────────────────────────────────────────────────────────

public sealed record MutedTagDto(
    long MutedTagId,
    long SemanticTagId,
    DateTime MutedAt
);

// ─── DataExportRequest DTOs ───────────────────────────────────────────────────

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
