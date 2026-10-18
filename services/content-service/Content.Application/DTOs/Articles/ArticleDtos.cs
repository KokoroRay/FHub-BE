namespace Content.Application.DTOs.Articles;

public sealed record ArticleRequest(string Title, string Content, string? Summary = null,
    string? CoverImageUrl = null, string Status = "DRAFT", long[]? SemanticTagIds = null,
    string ArticleType = "ARTICLE");

public sealed record ArticleDto(long ArticleId, long? AuthorUserId, string Title, string? Summary,
    string Content, string? CoverImageUrl, string Status, bool AreCommentsLocked,
    DateTime? PublishedAt, DateTime CreatedAt, DateTime UpdatedAt, uint Version, long[] SemanticTagIds,
    long? AuthorStaffId = null, string ArticleType = "ARTICLE");

public sealed record ArticleListItem(long ArticleId, long? AuthorUserId, string Title, string? Summary,
    string? CoverImageUrl, string Status, DateTime? PublishedAt, DateTime CreatedAt, uint Version,
    long[] SemanticTagIds, long? AuthorStaffId = null, string ArticleType = "ARTICLE");

public sealed record ArticlePage(IReadOnlyList<ArticleListItem> Items, int TotalCount, int PageNumber, int PageSize);

public sealed record ApiResponse<T>(bool Success, string Message, T? Data,
    IReadOnlyList<string>? Errors = null, string? Code = null, string? TraceId = null);
