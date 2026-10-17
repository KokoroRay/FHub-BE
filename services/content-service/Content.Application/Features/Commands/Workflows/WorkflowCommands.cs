using Content.Application.DTOs.Workflows;
using MediatR;

namespace Content.Application.Features.Commands.Workflows;

/// <summary>Command: create a new workflow post with its initial steps.</summary>
public sealed record CreateWorkflowCommand(
    long AuthorUserId,
    CreateWorkflowRequest Request) : IRequest<WorkflowDetailDto>;

/// <summary>
/// Command: update an existing workflow post.
/// Only the original author may update. Steps are fully replaced.
/// </summary>
public sealed record UpdateWorkflowCommand(
    long RequestingUserId,
    long WorkflowId,
    UpdateWorkflowRequest Request) : IRequest<WorkflowDetailDto>;

/// <summary>
/// Command: soft-delete a workflow post.
/// Only the original author may delete.
/// </summary>
public sealed record DeleteWorkflowCommand(
    long RequestingUserId,
    long WorkflowId) : IRequest;
