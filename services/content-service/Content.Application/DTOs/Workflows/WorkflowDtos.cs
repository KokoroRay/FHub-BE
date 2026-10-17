namespace Content.Application.DTOs.Workflows;

// ─── Request DTOs ───────────────────────────────────────────────────────────

/// <summary>
/// Payload for creating a new workflow post.
/// Steps must contain at least one entry; StepNumbers must be unique and >= 1.
/// </summary>
public sealed record CreateWorkflowRequest(
    string Title,
    string? Summary,
    long? CourseId,
    IReadOnlyList<WorkflowStepRequest> Steps,
    long[]? SemanticTagIds = null,
    string Status = "DRAFT");

/// <summary>
/// Payload for updating an existing workflow post.
/// Sending a new Steps list fully replaces the current steps.
/// </summary>
public sealed record UpdateWorkflowRequest(
    string Title,
    string? Summary,
    long? CourseId,
    string Status,
    IReadOnlyList<WorkflowStepRequest> Steps,
    long[]? SemanticTagIds = null);

/// <summary>A single step inside a workflow create/update request.</summary>
public sealed record WorkflowStepRequest(
    int StepNumber,
    string Title,
    string Content,
    string? MediaUrl = null);

// ─── Response DTOs ──────────────────────────────────────────────────────────

/// <summary>Summarised workflow item used in list responses.</summary>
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

/// <summary>Full workflow detail including ordered steps and tags.</summary>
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

/// <summary>A single step inside a workflow detail response.</summary>
public sealed record WorkflowStepDto(
    long WorkflowStepId,
    int StepNumber,
    string Title,
    string Content,
    string? MediaUrl,
    DateTime CreatedAt,
    DateTime UpdatedAt);

/// <summary>Paged result wrapper for workflow list queries.</summary>
public sealed record WorkflowPage(
    IReadOnlyList<WorkflowListItemDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);
