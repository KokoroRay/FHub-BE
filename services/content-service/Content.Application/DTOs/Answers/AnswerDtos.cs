namespace Content.Application.DTOs.Answers;

// --- Request DTOs ---

// Payload tạo câu trả lời với tư cách Alumni Expert (IsAnonymous phải là false để xác minh danh tính chuyên gia).
public sealed record CreateExpertAnswerRequest(
    string Body,
    bool IsAnonymous = false);

// Payload cập nhật câu trả lời hiện có của Alumni Expert.
public sealed record UpdateExpertAnswerRequest(
    string Body,
    bool IsAnonymous = false);

// Payload tạo câu hỏi mới trong kho tri thức hỏi đáp (Q&A).
public sealed record CreateQuestionRequest(
    string Title,
    string Body,
    long? CourseId = null,
    bool IsAnonymous = false,
    long[]? SemanticTagIds = null);

// --- Response DTOs ---

// Thông tin chi tiết của một câu trả lời (bao gồm trạng thái xác minh của Alumni Expert).
public sealed record AnswerDetailDto(
    long AnswerId,
    long QuestionId,
    long? AuthorUserId,
    string Body,
    bool IsAnonymous,
    bool IsModeratorVerified,
    long? VerifiedByStaffId,
    DateTime? VerifiedAt,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);

// Danh sách câu trả lời có phân trang cho một câu hỏi.
public sealed record AnswerPage(
    IReadOnlyList<AnswerDetailDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);

// Thông tin chi tiết đầy đủ của một câu hỏi.
public sealed record QuestionDetailDto(
    long QuestionId,
    long? AuthorUserId,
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

