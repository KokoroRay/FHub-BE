using Content.Application.DTOs.Workflows;
using MediatR;

namespace Content.Application.Features.Queries.Workflows;

/// <summary>
/// Query: paginated list of workflows.
/// When Mine=true returns the caller's own workflows (all statuses).
/// When Mine=false returns only PUBLISHED workflows visible to everyone.
/// </summary>
public sealed record GetWorkflowsListQuery(
    long UserId,
    long? CourseId = null,
    string? Search = null,
    bool Mine = false,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null) : IRequest<WorkflowPage>;

/// <summary>Query: full detail of a single workflow by id.</summary>
public sealed record GetWorkflowDetailQuery(
    long UserId,
    long WorkflowId) : IRequest<WorkflowDetailDto>;
