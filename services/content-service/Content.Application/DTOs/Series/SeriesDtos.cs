namespace Content.Application.DTOs.Series;

// --- Request DTOs ---

// Payload tạo mới một chuỗi bài viết (Series).
public record CreateSeriesRequest(
    string Title,
    string? Description,
    string? CoverImageUrl);

// Payload cập nhật thông tin chuỗi bài viết (tiêu đề, mô tả, ảnh bìa, trạng thái).
public record UpdateSeriesRequest(
    string Title,
    string? Description,
    string? CoverImageUrl,
    string Status);

// Payload thêm một mục nội dung (ARTICLE, WORKFLOW hoặc QUESTION) vào chuỗi bài viết.
public record AddSeriesItemRequest(
    // Loại nội dung: "ARTICLE", "WORKFLOW" hoặc "QUESTION"
    string ContentType,
    long ContentId);

// Vị trí mới của một mục trong yêu cầu sắp xếp lại thứ tự.
public record SeriesItemPositionRequest(
    long SeriesItemId,
    int NewPosition);

// Payload sắp xếp lại thứ tự toàn bộ các mục trong chuỗi bài viết.
public record ReorderSeriesItemsRequest(
    IReadOnlyList<SeriesItemPositionRequest> Items);

// --- Response DTOs ---

// Thông tin một mục nội dung thuộc chuỗi bài viết.
public record SeriesItemDto(
    long SeriesItemId,
    long SeriesId,
    string ContentType,
    long ContentId,
    int Position,
    DateTime AddedAt,
    string? Title = null);

// Thông tin chi tiết đầy đủ của chuỗi bài viết kèm danh sách các mục.
public record SeriesDetailDto(
    long SeriesId,
    long AuthorUserId,
    string Title,
    string? Description,
    string? CoverImageUrl,
    string Status,
    DateTime? PublishedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<SeriesItemDto> Items);

// Thông tin tóm tắt chuỗi bài viết hiển thị trong danh sách.
public record SeriesListItemDto(
    long SeriesId,
    long AuthorUserId,
    string Title,
    string? Description,
    string? CoverImageUrl,
    string Status,
    DateTime? PublishedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int ItemCount);

// Kết quả phân trang danh sách chuỗi bài viết.
public record SeriesPage(
    IReadOnlyList<SeriesListItemDto> Items,
    long TotalCount,
    int PageNumber,
    int PageSize);
