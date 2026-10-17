using Content.Application.DTOs.Workflows;
using Content.Application.Interfaces;
using Content.Application.Validators.Workflows;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Commands.Workflows;

/// <summary>
/// Handles all write operations for Workflow Management:
/// Create, Update (full replace including steps), and soft-Delete.
/// </summary>
public sealed class WorkflowCommandHandlers(
    IWorkflowRepository repository,
    TimeProvider clock) :
    IRequestHandler<CreateWorkflowCommand, WorkflowDetailDto>,
    IRequestHandler<UpdateWorkflowCommand, WorkflowDetailDto>,
    IRequestHandler<DeleteWorkflowCommand>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    // ─── Create ──────────────────────────────────────────────────────────────

    public async Task<WorkflowDetailDto> Handle(CreateWorkflowCommand request, CancellationToken ct)
    {
        if (request.AuthorUserId <= 0)
            throw new WorkflowException("VALIDATION_ERROR", "AuthorUserId must be a positive integer.");

        var req = request.Request ?? throw new WorkflowException("VALIDATION_ERROR", "Request payload is required.");

        // Validate title
        if (!WorkflowTextRules.IsTitleValid(req.Title, out var titleError))
            throw new WorkflowException("VALIDATION_ERROR", titleError);

        // Validate summary
        if (!WorkflowTextRules.IsSummaryValid(req.Summary, out var summaryError))
            throw new WorkflowException("VALIDATION_ERROR", summaryError);

        // Validate status (defaults to DRAFT if not specified)
        var rawStatus = req.Status ?? "DRAFT";
        if (!WorkflowTextRules.IsStatusValid(rawStatus, out var statusError))
            throw new WorkflowException("VALIDATION_ERROR", statusError);

        // Validate courseId
        if (!WorkflowTextRules.IsCourseIdValid(req.CourseId, out var courseError))
            throw new WorkflowException("VALIDATION_ERROR", courseError);

        // Validate semanticTagIds
        if (!WorkflowTextRules.AreSemanticTagsValid(req.SemanticTagIds, out var tagsError))
            throw new WorkflowException("VALIDATION_ERROR", tagsError);

        // Validate steps
        var stepTuples = (req.Steps ?? [])
            .Select(s => (s.StepNumber, s.Title, s.Content, s.MediaUrl))
            .ToList();

        if (!WorkflowTextRules.AreStepsValid(stepTuples, out var stepsError))
            throw new WorkflowException("VALIDATION_ERROR", stepsError);

        var now = Now;
        var normalizedStatus = rawStatus.Trim().ToUpperInvariant();

        var workflow = new Workflow
        {
            AuthorUserId = request.AuthorUserId,
            CourseId = req.CourseId,
            Title = WorkflowTextRules.NormalizeSingleLine(req.Title),
            Summary = string.IsNullOrWhiteSpace(req.Summary) ? null : req.Summary.Trim(),
            IsPinned = false,
            AreCommentsLocked = false,
            Status = normalizedStatus,
            PublishedAt = normalizedStatus == "PUBLISHED" ? now : null,
            CreatedAt = now,
            UpdatedAt = now
        };

        // Add steps ordered by StepNumber
        foreach (var step in stepTuples.OrderBy(s => s.StepNumber))
        {
            workflow.WorkflowSteps.Add(new WorkflowStep
            {
                StepNumber = step.StepNumber,
                Title = WorkflowTextRules.NormalizeSingleLine(step.Title),
                Content = step.Content.Trim(),
                MediaUrl = string.IsNullOrWhiteSpace(step.MediaUrl) ? null : step.MediaUrl.Trim(),
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        ApplyTags(workflow, req.SemanticTagIds, request.AuthorUserId, now);

        repository.Add(workflow);
        await repository.SaveAsync(workflow, ct);

        return MapDetail(workflow);
    }

    // ─── Update ──────────────────────────────────────────────────────────────

    public async Task<WorkflowDetailDto> Handle(UpdateWorkflowCommand request, CancellationToken ct)
    {
        if (request.RequestingUserId <= 0 || request.WorkflowId <= 0)
            throw new WorkflowException("VALIDATION_ERROR", "RequestingUserId and WorkflowId must be positive integers.");

        var workflow = await repository.FindAsync(request.WorkflowId, ct);

        if (workflow is null || workflow.DeletedAt.HasValue)
            throw new WorkflowException("NOT_FOUND", "Workflow not found.");

        if (workflow.AuthorUserId != request.RequestingUserId)
            throw new WorkflowException("FORBIDDEN", "Only the author can update this workflow.");

        if (workflow.Status is not ("DRAFT" or "PUBLISHED"))
            throw new WorkflowException("INVALID_STATE", "This workflow cannot be edited in its current moderation state.");

        var req = request.Request ?? throw new WorkflowException("VALIDATION_ERROR", "Request payload is required.");

        // Validate title
        if (!WorkflowTextRules.IsTitleValid(req.Title, out var titleError))
            throw new WorkflowException("VALIDATION_ERROR", titleError);

        // Validate summary
        if (!WorkflowTextRules.IsSummaryValid(req.Summary, out var summaryError))
            throw new WorkflowException("VALIDATION_ERROR", summaryError);

        // Validate status
        if (!WorkflowTextRules.IsStatusValid(req.Status, out var statusError))
            throw new WorkflowException("VALIDATION_ERROR", statusError);

        // Validate courseId
        if (!WorkflowTextRules.IsCourseIdValid(req.CourseId, out var courseError))
            throw new WorkflowException("VALIDATION_ERROR", courseError);

        // Validate semanticTagIds
        if (!WorkflowTextRules.AreSemanticTagsValid(req.SemanticTagIds, out var tagsError))
            throw new WorkflowException("VALIDATION_ERROR", tagsError);

        // Validate steps
        var stepTuples = (req.Steps ?? [])
            .Select(s => (s.StepNumber, s.Title, s.Content, s.MediaUrl))
            .ToList();

        if (!WorkflowTextRules.AreStepsValid(stepTuples, out var stepsError))
            throw new WorkflowException("VALIDATION_ERROR", stepsError);

        var now = Now;
        var normalizedStatus = req.Status.Trim().ToUpperInvariant();

        // Apply scalar updates
        workflow.Title = WorkflowTextRules.NormalizeSingleLine(req.Title);
        workflow.Summary = string.IsNullOrWhiteSpace(req.Summary) ? null : req.Summary.Trim();
        workflow.CourseId = req.CourseId;
        workflow.Status = normalizedStatus;
        workflow.UpdatedAt = now;

        // Set/clear PublishedAt
        if (normalizedStatus == "PUBLISHED" && workflow.PublishedAt is null)
            workflow.PublishedAt = now;
        else if (normalizedStatus == "DRAFT")
            workflow.PublishedAt = null;

        // Full replace of steps: clear existing, add new ones
        workflow.WorkflowSteps.Clear();
        foreach (var step in stepTuples.OrderBy(s => s.StepNumber))
        {
            workflow.WorkflowSteps.Add(new WorkflowStep
            {
                StepNumber = step.StepNumber,
                Title = WorkflowTextRules.NormalizeSingleLine(step.Title),
                Content = step.Content.Trim(),
                MediaUrl = string.IsNullOrWhiteSpace(step.MediaUrl) ? null : step.MediaUrl.Trim(),
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        ApplyTags(workflow, req.SemanticTagIds, request.RequestingUserId, now);

        await repository.SaveAsync(workflow, ct);

        return MapDetail(workflow);
    }

    // ─── Delete ──────────────────────────────────────────────────────────────

    public async Task Handle(DeleteWorkflowCommand request, CancellationToken ct)
    {
        if (request.RequestingUserId <= 0 || request.WorkflowId <= 0)
            throw new WorkflowException("VALIDATION_ERROR", "RequestingUserId and WorkflowId must be positive integers.");

        var workflow = await repository.FindAsync(request.WorkflowId, ct);

        if (workflow is null || workflow.DeletedAt.HasValue)
            throw new WorkflowException("NOT_FOUND", "Workflow not found.");

        if (workflow.AuthorUserId != request.RequestingUserId)
            throw new WorkflowException("FORBIDDEN", "Only the author can delete this workflow.");

        workflow.DeletedAt = Now;
        workflow.UpdatedAt = Now;

        await repository.SaveAsync(workflow, ct);
    }

    // ─── Private helpers ─────────────────────────────────────────────────────

    private static void ApplyTags(Workflow workflow, long[]? tagIds, long userId, DateTime now)
    {
        var ids = tagIds ?? [];

        // Remove tags no longer in the new set
        foreach (var tag in workflow.ContentTags.Where(t => !ids.Contains(t.SemanticTagId)).ToArray())
            workflow.ContentTags.Remove(tag);

        // Add new tags not already present
        foreach (var id in ids.Where(id => workflow.ContentTags.All(t => t.SemanticTagId != id)))
            workflow.ContentTags.Add(new ContentTag
            {
                SemanticTagId = id,
                AssignedByUserId = userId,
                AssignedAt = now
            });
    }

    internal static WorkflowDetailDto MapDetail(Workflow w) => new(
        w.WorkflowId,
        w.AuthorUserId,
        w.CourseId,
        w.Title,
        w.Summary,
        w.IsPinned,
        w.AreCommentsLocked,
        w.Status,
        w.PublishedAt,
        w.CreatedAt,
        w.UpdatedAt,
        w.WorkflowSteps
            .OrderBy(s => s.StepNumber)
            .Select(s => new WorkflowStepDto(
                s.WorkflowStepId,
                s.StepNumber,
                s.Title,
                s.Content,
                s.MediaUrl,
                s.CreatedAt,
                s.UpdatedAt))
            .ToList(),
        w.ContentTags.Select(t => t.SemanticTagId).Order().ToArray());
}
