using Content.Application.Features.Commands.Workflows;
using Content.Application.Features.Queries.Workflows;
using FluentValidation;

namespace Content.Application.Validators.Workflows;

// Bộ kiểm tra hợp lệ cho lệnh tạo mới bài viết quy trình.
public sealed class CreateWorkflowValidator : AbstractValidator<CreateWorkflowCommand>
{
    public CreateWorkflowValidator()
    {
        RuleFor(x => x.AuthorUserId)
            .GreaterThan(0)
            .WithMessage("AuthorUserId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull()
            .WithMessage("Workflow request payload is required.");

        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.Title)
                .Custom((title, ctx) =>
                {
                    if (!WorkflowTextRules.IsTitleValid(title, out var err))
                        ctx.AddFailure(nameof(CreateWorkflowCommand.Request.Title), err);
                });

            RuleFor(x => x.Request.Summary)
                .Custom((summary, ctx) =>
                {
                    if (!WorkflowTextRules.IsSummaryValid(summary, out var err))
                        ctx.AddFailure(nameof(CreateWorkflowCommand.Request.Summary), err);
                });

            RuleFor(x => x.Request.Status)
                .Custom((status, ctx) =>
                {
                    if (!WorkflowTextRules.IsStatusValid(status ?? "DRAFT", out var err))
                        ctx.AddFailure(nameof(CreateWorkflowCommand.Request.Status), err);
                });

            RuleFor(x => x.Request.CourseId)
                .Custom((courseId, ctx) =>
                {
                    if (!WorkflowTextRules.IsCourseIdValid(courseId, out var err))
                        ctx.AddFailure(nameof(CreateWorkflowCommand.Request.CourseId), err);
                });

            RuleFor(x => x.Request.SemanticTagIds)
                .Custom((tags, ctx) =>
                {
                    if (!WorkflowTextRules.AreSemanticTagsValid(tags, out var err))
                        ctx.AddFailure(nameof(CreateWorkflowCommand.Request.SemanticTagIds), err);
                });

            RuleFor(x => x.Request.Steps)
                .Custom((steps, ctx) =>
                {
                    var tuples = (steps ?? [])
                        .Select(s => s is null ? (0, string.Empty, string.Empty, (string?)null) : (s.StepNumber, s.Title, s.Content, s.MediaUrl))
                        .ToList();
                    if (!WorkflowTextRules.AreStepsValid(tuples, out var err))
                        ctx.AddFailure(nameof(CreateWorkflowCommand.Request.Steps), err);
                });
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh cập nhật bài viết quy trình.
public sealed class UpdateWorkflowValidator : AbstractValidator<UpdateWorkflowCommand>
{
    public UpdateWorkflowValidator()
    {
        RuleFor(x => x.RequestingUserId)
            .GreaterThan(0)
            .WithMessage("RequestingUserId must be a positive integer.");

        RuleFor(x => x.WorkflowId)
            .GreaterThan(0)
            .WithMessage("WorkflowId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull()
            .WithMessage("Workflow update payload is required.");

        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.Title)
                .Custom((title, ctx) =>
                {
                    if (!WorkflowTextRules.IsTitleValid(title, out var err))
                        ctx.AddFailure(nameof(UpdateWorkflowCommand.Request.Title), err);
                });

            RuleFor(x => x.Request.Summary)
                .Custom((summary, ctx) =>
                {
                    if (!WorkflowTextRules.IsSummaryValid(summary, out var err))
                        ctx.AddFailure(nameof(UpdateWorkflowCommand.Request.Summary), err);
                });

            RuleFor(x => x.Request.Status)
                .Custom((status, ctx) =>
                {
                    if (!WorkflowTextRules.IsStatusValid(status, out var err))
                        ctx.AddFailure(nameof(UpdateWorkflowCommand.Request.Status), err);
                });

            RuleFor(x => x.Request.CourseId)
                .Custom((courseId, ctx) =>
                {
                    if (!WorkflowTextRules.IsCourseIdValid(courseId, out var err))
                        ctx.AddFailure(nameof(UpdateWorkflowCommand.Request.CourseId), err);
                });

            RuleFor(x => x.Request.SemanticTagIds)
                .Custom((tags, ctx) =>
                {
                    if (!WorkflowTextRules.AreSemanticTagsValid(tags, out var err))
                        ctx.AddFailure(nameof(UpdateWorkflowCommand.Request.SemanticTagIds), err);
                });

            RuleFor(x => x.Request.Steps)
                .Custom((steps, ctx) =>
                {
                    var tuples = (steps ?? [])
                        .Select(s => s is null ? (0, string.Empty, string.Empty, (string?)null) : (s.StepNumber, s.Title, s.Content, s.MediaUrl))
                        .ToList();
                    if (!WorkflowTextRules.AreStepsValid(tuples, out var err))
                        ctx.AddFailure(nameof(UpdateWorkflowCommand.Request.Steps), err);
                });
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh xóa mềm bài viết quy trình.
public sealed class DeleteWorkflowValidator : AbstractValidator<DeleteWorkflowCommand>
{
    public DeleteWorkflowValidator()
    {
        RuleFor(x => x.RequestingUserId).GreaterThan(0);
        RuleFor(x => x.WorkflowId).GreaterThan(0);
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn chi tiết bài viết quy trình.
public sealed class GetWorkflowDetailValidator : AbstractValidator<GetWorkflowDetailQuery>
{
    public GetWorkflowDetailValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.WorkflowId).GreaterThan(0);
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn danh sách bài viết quy trình.
public sealed class GetWorkflowsListValidator : AbstractValidator<GetWorkflowsListQuery>
{
    private static readonly HashSet<string> AllowedSorts = new(StringComparer.OrdinalIgnoreCase)
    {
        "createdat_desc", "createdat_asc", "title_asc", "title_desc", "published_desc"
    };

    public GetWorkflowsListValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.PageNumber).InclusiveBetween(1, 100_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.CourseId).GreaterThan(0).When(x => x.CourseId.HasValue);
        RuleFor(x => x.Search)
            .MaximumLength(200)
            .Must(s => s is null || (WorkflowTextRules.NotContainControlCharacters(s, false)
                                     && WorkflowTextRules.NotContainHtmlOrScript(s)
                                     && WorkflowTextRules.NotContainDangerousSqlKeywords(s)))
            .WithMessage("Search query contains invalid or dangerous characters.");
        RuleFor(x => x.SortBy)
            .Must(s => string.IsNullOrWhiteSpace(s) || AllowedSorts.Contains(s.Trim()))
            .WithMessage("SortBy must be one of: createdat_desc, createdat_asc, title_asc, title_desc, published_desc.");
    }
}

