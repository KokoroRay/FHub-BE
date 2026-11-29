namespace Content.Application.DTOs.Questions;

// Thông tin tóm tắt của câu hỏi trong danh sách.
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

// Thông tin chi tiết đầy đủ của câu hỏi (kèm câu trả lời hay nhất nếu có).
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

// Payload tạo câu hỏi mới.
public sealed record CreateQuestionRequest(
    string Title,
    string Body,
    long? CourseId = null,
    bool IsAnonymous = false,
    long[]? SemanticTagIds = null);

// Payload cập nhật câu hỏi hiện có.
public sealed record UpdateQuestionRequest(
    string? Title = null,
    string? Body = null,
    long? CourseId = null,
    bool? IsAnonymous = null,
    long[]? SemanticTagIds = null);

// Kết quả phân trang danh sách câu hỏi.
public sealed record QuestionPage(
    IReadOnlyList<QuestionListItemDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);

// Thông tin chi tiết của một câu trả lời kèm danh sách bình luận.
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

// Payload tạo câu trả lời mới cho câu hỏi.
public sealed record CreateAnswerRequest(
    string Body,
    bool IsAnonymous = false);

// Payload cập nhật câu trả lời hiện có.
public sealed record UpdateAnswerRequest(
    string Body,
    bool? IsAnonymous = null);

// Thông tin chi tiết của một bình luận và các phản hồi con.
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

// Payload tạo bình luận mới (hỗ trợ trả lời bình luận cha).
public sealed record CreateCommentRequest(
    string Body,
    bool IsAnonymous = false,
    long? ParentCommentId = null);

// Payload cập nhật nội dung bình luận hiện có.
public sealed record UpdateCommentRequest(
    string Body,
    bool? IsAnonymous = null);
