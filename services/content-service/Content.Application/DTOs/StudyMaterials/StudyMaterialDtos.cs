namespace Content.Application.DTOs.StudyMaterials;

public sealed record UploadMaterialFileRequest(
    long CourseId,
    string Title,
    string? Description = null,
    long[]? SemanticTagIds = null);

public sealed record AddMaterialLinkRequest(
    long CourseId,
    string Title,
    string ExternalUrl,
    string? Description = null,
    long[]? SemanticTagIds = null);

public sealed record UpdateMaterialMetadataRequest(
    string Title,
    string? Description = null,
    string? ExternalUrl = null,
    long[]? SemanticTagIds = null);

public sealed record StudyMaterialDto(
    long StudyMaterialId,
    long UploaderUserId,
    long CourseId,
    string Title,
    string? Description,
    string MaterialType,
    string? FileName,
    long? FileSizeBytes,
    string? MimeType,
    string? ExternalUrl,
    bool IsPinned,
    string Status,
    int DownloadCount,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    long[] SemanticTagIds);

public sealed record StudyMaterialListItemDto(
    long StudyMaterialId,
    long UploaderUserId,
    long CourseId,
    string Title,
    string? Description,
    string MaterialType,
    string? FileName,
    long? FileSizeBytes,
    string? MimeType,
    string? ExternalUrl,
    bool IsPinned,
    string Status,
    int DownloadCount,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    long[] SemanticTagIds);

public sealed record StudyMaterialPage(
    IReadOnlyList<StudyMaterialListItemDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);

public sealed record StudyMaterialDownloadResult(
    Stream FileStream,
    string ContentType,
    string FileName);

