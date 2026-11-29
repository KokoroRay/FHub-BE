namespace Content.Application.DTOs.Workflows;

// --- Request DTOs ---

// Payload tạo bài viết quy trình (Workflow); yêu cầu ít nhất 1 bước với StepNumber duy nhất >= 1.
public sealed record CreateWorkflowRequest(
    string Title,
    string? Summary,
    long? CourseId,
    IReadOnlyList<WorkflowStepRequest> Steps,
    long[]? SemanticTagIds = null,
    string Status = "DRAFT");

// Payload cập nhật bài viết quy trình; danh sách Steps gửi lên sẽ thay thế toàn bộ các bước hiện có.
public sealed record UpdateWorkflowRequest(
    string Title,
    string? Summary,
    long? CourseId,
    string Status,
    IReadOnlyList<WorkflowStepRequest> Steps,
    long[]? SemanticTagIds = null);

// Thông tin một bước trong yêu cầu tạo hoặc cập nhật quy trình.
public sealed record WorkflowStepRequest(
    int StepNumber,
    string Title,
    string Content,
    string? MediaUrl = null);

// --- Response DTOs ---

// Thông tin tóm tắt của quy trình hiển thị trong danh sách.
public sealed record WorkflowListItemDto(
    long WorkflowId,
    long AuthorUserId,
    long? CourseId,
    string Title,
    string? Summary,
    bool IsPinned,
    bool AreCommentsLocked,
    string Status,
    DateTime? PublishedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int StepCount,
    long[] SemanticTagIds);

// Thông tin chi tiết đầy đủ của quy trình kèm danh sách các bước và thẻ ngữ nghĩa.
public sealed record WorkflowDetailDto(
    long WorkflowId,
    long AuthorUserId,
    long? CourseId,
    string Title,
    string? Summary,
    bool IsPinned,
    bool AreCommentsLocked,
    string Status,
    DateTime? PublishedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<WorkflowStepDto> Steps,
    long[] SemanticTagIds);

// Thông tin chi tiết của một bước trong quy trình.
public sealed record WorkflowStepDto(
    long WorkflowStepId,
    int StepNumber,
    string Title,
    string Content,
    string? MediaUrl,
    DateTime CreatedAt,
    DateTime UpdatedAt);

// Kết quả phân trang danh sách quy trình.
public sealed record WorkflowPage(
    IReadOnlyList<WorkflowListItemDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);
