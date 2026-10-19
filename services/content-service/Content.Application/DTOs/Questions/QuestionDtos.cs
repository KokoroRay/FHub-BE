namespace Content.Application.DTOs.Questions;

public sealed record QuestionListItemDto(
    long QuestionId,
    long? AuthorUserId,
    string? AuthorDisplayName,
    long? CourseId,
    string Title,
    string Body,
    bool IsAnonymous,
    bool IsPinned,
    bool AreCommentsLocked,
    string Status,
    int ViewCount,
    int AnswerCount,
    int CommentCount,
    bool HasBestAnswer,
    long? BestAnswerId,
    DateTime? ResolvedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    long[] SemanticTagIds);

public sealed record QuestionDetailDto(
    long QuestionId,
    long? AuthorUserId,
    string? AuthorDisplayName,
    long? CourseId,
    string Title,
    string Body,
    bool IsAnonymous,
    bool IsPinned,
    bool AreCommentsLocked,
    string Status,
    int ViewCount,
    int AnswerCount,
    int CommentCount,
    bool HasBestAnswer,
    long? BestAnswerId,
    DateTime? ResolvedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    long[] SemanticTagIds,
    AnswerDto? BestAnswer = null);

public sealed record CreateQuestionRequest(
    string Title,
    string Body,
    long? CourseId = null,
    bool IsAnonymous = false,
    long[]? SemanticTagIds = null);

public sealed record UpdateQuestionRequest(
    string? Title = null,
    string? Body = null,
    long? CourseId = null,
    bool? IsAnonymous = null,
    long[]? SemanticTagIds = null);

public sealed record QuestionPage(
    IReadOnlyList<QuestionListItemDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);

public sealed record AnswerDto(
    long AnswerId,
    long QuestionId,
    long? AuthorUserId,
    string? AuthorDisplayName,
    string Body,
    bool IsAnonymous,
    bool IsModeratorVerified,
    long? VerifiedByStaffId,
    DateTime? VerifiedAt,
    string Status,
    bool IsBestAnswer,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int CommentsCount,
    IReadOnlyList<CommentDto>? Comments = null);

public sealed record CreateAnswerRequest(
    string Body,
    bool IsAnonymous = false);

public sealed record UpdateAnswerRequest(
    string Body,
    bool? IsAnonymous = null);

public sealed record CommentDto(
    long CommentId,
    long? QuestionId,
    long? AnswerId,
    long? AuthorUserId,
    string? AuthorDisplayName,
    long? ParentCommentId,
    string Body,
    bool IsAnonymous,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<CommentDto>? Replies = null);

public sealed record CreateCommentRequest(
    string Body,
    bool IsAnonymous = false,
    long? ParentCommentId = null);

public sealed record UpdateCommentRequest(
    string Body,
    bool? IsAnonymous = null);
