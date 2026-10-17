using Content.Application.DTOs.Workflows;
using Content.Application.Features.Commands.Workflows;
using Content.Application.Interfaces;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Queries.Workflows;

/// <summary>
/// Handles read operations for Workflow Management: list and detail.
/// </summary>
public sealed class WorkflowQueryHandlers(
    IWorkflowRepository repository) :
    IRequestHandler<GetWorkflowsListQuery, WorkflowPage>,
    IRequestHandler<GetWorkflowDetailQuery, WorkflowDetailDto>
{
    public Task<WorkflowPage> Handle(GetWorkflowsListQuery request, CancellationToken ct)
        => repository.ListAsync(request, ct);

    public async Task<WorkflowDetailDto> Handle(GetWorkflowDetailQuery request, CancellationToken ct)
    {
        var workflow = await repository.FindAsync(request.WorkflowId, ct);

        if (workflow is null || workflow.DeletedAt.HasValue)
            throw new WorkflowException("NOT_FOUND", "Workflow not found.");

        // Non-authors can only view published workflows
        if (workflow.Status != "PUBLISHED" && workflow.AuthorUserId != request.UserId)
            throw new WorkflowException("NOT_FOUND", "Workflow not found.");

        return WorkflowCommandHandlers.MapDetail(workflow);
    }
}
