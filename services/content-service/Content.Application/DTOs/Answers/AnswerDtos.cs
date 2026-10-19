namespace Content.Application.DTOs.Answers;

// ─── Request DTOs ───────────────────────────────────────────────────────────

/// <summary>
/// Payload for answering a question as an Alumni Expert.
/// IsAnonymous must be false for Alumni Expert answers so credentials can be verified.
/// </summary>
public sealed record CreateExpertAnswerRequest(
    string Body,
    bool IsAnonymous = false);

/// <summary>Payload for updating an existing Alumni Expert answer.</summary>
public sealed record UpdateExpertAnswerRequest(
    string Body,
    bool IsAnonymous = false);

/// <summary>Payload for creating a question in the Q&amp;A knowledge base.</summary>
public sealed record CreateQuestionRequest(
    string Title,
    string Body,
    long? CourseId = null,
    bool IsAnonymous = false,
    long[]? SemanticTagIds = null);

// ─── Response DTOs ──────────────────────────────────────────────────────────

/// <summary>Full detail of an Answer (including Alumni Expert verification status).</summary>
public sealed record AnswerDetailDto(
    long AnswerId,
    long QuestionId,
    long AuthorUserId,
    string Body,
    bool IsAnonymous,
    bool IsModeratorVerified,
    long? VerifiedByStaffId,
    DateTime? VerifiedAt,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);

/// <summary>Paginated list of Answers for a Question.</summary>
public sealed record AnswerPage(
    IReadOnlyList<AnswerDetailDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);

/// <summary>Full detail of a Question.</summary>
public sealed record QuestionDetailDto(
    long QuestionId,
    long AuthorUserId,
    long? CourseId,
    long? BestAnswerId,
    string Title,
    string Body,
    bool IsAnonymous,
    bool IsPinned,
    bool AreCommentsLocked,
    string Status,
    int ViewCount,
    DateTime? ResolvedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    long[] SemanticTagIds);

