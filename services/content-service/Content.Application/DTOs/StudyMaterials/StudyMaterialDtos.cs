namespace Content.Application.DTOs.StudyMaterials;

// Payload tải lên tài liệu học tập dạng tệp tin.
public sealed record UploadMaterialFileRequest(
    long? CourseId,
    string Title,
    string? Description = null,
    long[]? SemanticTagIds = null);

// Thông tin từng tệp tin tải lên đính kèm trong tài liệu học tập.
public sealed record UploadMaterialFileItem(
    Stream FileStream,
    string FileName,
    string ContentType,
    long FileSizeBytes);

// Payload thêm tài liệu học tập dạng đường dẫn ngoài (external link).
public sealed record AddMaterialLinkRequest(
    long? CourseId,
    string Title,
    string ExternalUrl,
    string? Description = null,
    long[]? SemanticTagIds = null);

// Payload cập nhật thông tin siêu dữ liệu của tài liệu học tập.
public sealed record UpdateMaterialMetadataRequest(
    string Title,
    string? Description = null,
    string? ExternalUrl = null,
    long[]? SemanticTagIds = null,
    long? CourseId = null,
    bool UpdateCourseId = false);

// Thông tin một tệp đính kèm thuộc tài liệu học tập.
public sealed record StudyMaterialFileDto(
    long StudyMaterialFileId,
    string FileName,
    long FileSizeBytes,
    string? MimeType,
    int DisplayOrder);

// Thông tin chi tiết đầy đủ của tài liệu học tập.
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

// Thông tin tài liệu học tập hiển thị trong danh sách.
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

// Kết quả phân trang danh sách tài liệu học tập.
public sealed record StudyMaterialPage(
    IReadOnlyList<StudyMaterialListItemDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);

// Kết quả luồng dữ liệu trả về khi tải xuống tệp tài liệu học tập.
public sealed record StudyMaterialDownloadResult(
    Stream FileStream,
    string ContentType,
    string FileName);
