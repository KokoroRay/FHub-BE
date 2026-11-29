namespace Content.Application.DTOs.Articles;

// Payload tạo hoặc cập nhật bài viết / tin tức.
public sealed record ArticleRequest(string Title, string Content, string? Summary = null,
    string? CoverImageUrl = null, string Status = "DRAFT", long[]? SemanticTagIds = null,
    string ArticleType = "ARTICLE");

// Thông tin chi tiết đầy đủ của một bài viết / tin tức.
public sealed record ArticleDto(long ArticleId, long? AuthorUserId, string Title, string? Summary,
    string Content, string? CoverImageUrl, string Status, bool AreCommentsLocked,
    DateTime? PublishedAt, DateTime CreatedAt, DateTime UpdatedAt, uint Version, long[] SemanticTagIds,
    long? AuthorStaffId = null, string ArticleType = "ARTICLE");

// Thông tin tóm tắt của bài viết dùng cho danh sách hiển thị.
public sealed record ArticleListItem(long ArticleId, long? AuthorUserId, string Title, string? Summary,
    string? CoverImageUrl, string Status, DateTime? PublishedAt, DateTime CreatedAt, uint Version,
    long[] SemanticTagIds, long? AuthorStaffId = null, string ArticleType = "ARTICLE");

// Kết quả phân trang danh sách bài viết.
public sealed record ArticlePage(IReadOnlyList<ArticleListItem> Items, int TotalCount, int PageNumber, int PageSize);

// Khung phản hồi API chuẩn dùng chung cho các endpoint.
public sealed record ApiResponse<T>(bool Success, string Message, T? Data,
    IReadOnlyList<string>? Errors = null, string? Code = null, string? TraceId = null);
