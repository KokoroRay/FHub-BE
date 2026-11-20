namespace Content.Application.DTOs.Series;

// ─── Request DTOs ─────────────────────────────────────────────────────────────

/// <summary>Request to create a new series.</summary>
public record CreateSeriesRequest(
    string Title,
    string? Description,
    string? CoverImageUrl);

/// <summary>Request to update series metadata (title, description, cover, status).</summary>
public record UpdateSeriesRequest(
    string Title,
    string? Description,
    string? CoverImageUrl,
    string Status);

/// <summary>Request to add a content item (Article, Workflow, or Question) to a series.</summary>
public record AddSeriesItemRequest(
    /// <summary>Content type: "ARTICLE", "WORKFLOW", or "QUESTION"</summary>
    string ContentType,
    long ContentId);

/// <summary>A single entry in a reorder request.</summary>
public record SeriesItemPositionRequest(
    long SeriesItemId,
    int NewPosition);

/// <summary>Request to reorder all items in a series atomically.</summary>
public record ReorderSeriesItemsRequest(
    IReadOnlyList<SeriesItemPositionRequest> Items);

// ─── Response DTOs ────────────────────────────────────────────────────────────

/// <summary>Single item within a series.</summary>
public record SeriesItemDto(
    long SeriesItemId,
    long SeriesId,
    string ContentType,
    long ContentId,
    int Position,
    DateTime AddedAt,
    string? Title = null);

/// <summary>Full series detail including all items.</summary>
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

/// <summary>Lightweight series entry used in list responses.</summary>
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

/// <summary>Paginated list of series.</summary>
public record SeriesPage(
    IReadOnlyList<SeriesListItemDto> Items,
    long TotalCount,
    int PageNumber,
    int PageSize);
