namespace Content.Application.DTOs.StudyMaterials;

public sealed record UploadMaterialFileRequest(
    long? CourseId,
    string Title,
    string? Description = null,
    long[]? SemanticTagIds = null);

public sealed record UploadMaterialFileItem(
    Stream FileStream,
    string FileName,
    string ContentType,
    long FileSizeBytes);

public sealed record AddMaterialLinkRequest(
    long? CourseId,
    string Title,
    string ExternalUrl,
    string? Description = null,
    long[]? SemanticTagIds = null);

public sealed record UpdateMaterialMetadataRequest(
    string Title,
    string? Description = null,
    string? ExternalUrl = null,
    long[]? SemanticTagIds = null,
    long? CourseId = null,
    bool UpdateCourseId = false);

public sealed record StudyMaterialFileDto(
    long StudyMaterialFileId,
    string FileName,
    long FileSizeBytes,
    string? MimeType,
    int DisplayOrder);

public sealed record StudyMaterialDto(
    long StudyMaterialId,
    long UploaderUserId,
    long? CourseId,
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
    long[] SemanticTagIds,
    IReadOnlyList<StudyMaterialFileDto>? Files = null);

public sealed record StudyMaterialListItemDto(
    long StudyMaterialId,
    long UploaderUserId,
    long? CourseId,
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
    long[] SemanticTagIds,
    IReadOnlyList<StudyMaterialFileDto>? Files = null);

public sealed record StudyMaterialPage(
    IReadOnlyList<StudyMaterialListItemDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);

public sealed record StudyMaterialDownloadResult(
    Stream FileStream,
    string ContentType,
    string FileName);
