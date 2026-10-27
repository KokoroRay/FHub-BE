using Content.Application.DTOs.Questions;
using Content.Application.Features.Commands.Questions;
using Content.Application.Features.Queries.Questions;
using FluentValidation;

namespace Content.Application.Validators.Questions;

public static class QuestionTextRules
{
    public static bool NotContainScript(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return true;
        var lower = text.ToLowerInvariant();
        return !lower.Contains("<script") && !lower.Contains("javascript:");
    }
}

public sealed class CreateQuestionRequestValidator : AbstractValidator<CreateQuestionRequest>
{
    public CreateQuestionRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MinimumLength(5).WithMessage("Title must be at least 5 characters.")
            .MaximumLength(300).WithMessage("Title must not exceed 300 characters.")
            .Must(QuestionTextRules.NotContainScript).WithMessage("Title must not contain script tags.");

        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Body is required.")
            .MinimumLength(5).WithMessage("Body must be at least 5 characters.")
            .MaximumLength(50000).WithMessage("Body must not exceed 50000 characters.")
            .Must(QuestionTextRules.NotContainScript).WithMessage("Body must not contain dangerous scripts.");

        When(x => x.CourseId.HasValue, () =>
        {
            RuleFor(x => x.CourseId!.Value)
                .GreaterThan(0).WithMessage("CourseId must be a positive integer.");
        });

        When(x => x.SemanticTagIds != null, () =>
        {
            RuleFor(x => x.SemanticTagIds!)
                .Must(ids => ids.Length <= 10).WithMessage("A maximum of 10 semantic tags is allowed.")
                .Must(ids => ids.All(id => id > 0)).WithMessage("All semantic tag IDs must be positive integers.")
                .Must(ids => ids.Distinct().Count() == ids.Length).WithMessage("Semantic tag IDs must be distinct.");
        });
    }
}

public sealed class CreateQuestionCommandValidator : AbstractValidator<CreateQuestionCommand>
{
    public CreateQuestionCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new CreateQuestionRequestValidator());
    }
}

public sealed class UpdateQuestionRequestValidator : AbstractValidator<UpdateQuestionRequest>
{
    public UpdateQuestionRequestValidator()
    {
        When(x => !string.IsNullOrEmpty(x.Title), () =>
        {
            RuleFor(x => x.Title!)
                .MinimumLength(5).WithMessage("Title must be at least 5 characters.")
                .MaximumLength(300).WithMessage("Title must not exceed 300 characters.")
                .Must(QuestionTextRules.NotContainScript).WithMessage("Title must not contain script tags.");
        });

        When(x => !string.IsNullOrEmpty(x.Body), () =>
        {
            RuleFor(x => x.Body!)
                .MinimumLength(5).WithMessage("Body must be at least 5 characters.")
                .MaximumLength(50000).WithMessage("Body must not exceed 50000 characters.")
                .Must(QuestionTextRules.NotContainScript).WithMessage("Body must not contain dangerous scripts.");
        });

        When(x => x.CourseId.HasValue, () =>
        {
            RuleFor(x => x.CourseId!.Value)
                .GreaterThan(0).WithMessage("CourseId must be a positive integer.");
        });

        When(x => x.SemanticTagIds != null, () =>
        {
            RuleFor(x => x.SemanticTagIds!)
                .Must(ids => ids.Length <= 10).WithMessage("A maximum of 10 semantic tags is allowed.")
                .Must(ids => ids.All(id => id > 0)).WithMessage("All semantic tag IDs must be positive integers.")
                .Must(ids => ids.Distinct().Count() == ids.Length).WithMessage("Semantic tag IDs must be distinct.");
        });
    }
}

public sealed class UpdateQuestionCommandValidator : AbstractValidator<UpdateQuestionCommand>
{
    public UpdateQuestionCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.QuestionId)
            .GreaterThan(0).WithMessage("QuestionId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new UpdateQuestionRequestValidator());
    }
}

public sealed class DeleteQuestionCommandValidator : AbstractValidator<DeleteQuestionCommand>
{
    public DeleteQuestionCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.QuestionId)
            .GreaterThan(0).WithMessage("QuestionId must be a positive integer.");
    }
}

public sealed class GetQuestionsListQueryValidator : AbstractValidator<GetQuestionsListQuery>
{
    private static readonly HashSet<string> AllowedSort = new(StringComparer.OrdinalIgnoreCase)
    {
        "newest", "oldest", "views", "answers", "createdat_desc", "createdat_asc", "created_at", "created_at_desc", "created_at_asc", "upvotes", "unanswered"
    };

    public GetQuestionsListQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("PageNumber must be greater than or equal to 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");

        When(x => x.CourseId.HasValue, () =>
        {
            RuleFor(x => x.CourseId!.Value)
                .GreaterThan(0).WithMessage("CourseId must be a positive integer.");
        });

        When(x => x.SemanticTagId.HasValue, () =>
        {
            RuleFor(x => x.SemanticTagId!.Value)
                .GreaterThan(0).WithMessage("SemanticTagId must be a positive integer.");
        });

        When(x => !string.IsNullOrEmpty(x.Search), () =>
        {
            RuleFor(x => x.Search!)
                .MaximumLength(100).WithMessage("Search keyword must not exceed 100 characters.")
                .Must(QuestionTextRules.NotContainScript).WithMessage("Search keyword must not contain script injection.");
        });

        When(x => !string.IsNullOrEmpty(x.SortBy), () =>
        {
            RuleFor(x => x.SortBy!)
                .Must(AllowedSort.Contains)
                .WithMessage("SortBy must be one of: newest, oldest, views, answers.");
        });
    }
}

public sealed class GetQuestionDetailQueryValidator : AbstractValidator<GetQuestionDetailQuery>
{
    public GetQuestionDetailQueryValidator()
    {
        RuleFor(x => x.QuestionId)
            .GreaterThan(0).WithMessage("QuestionId must be a positive integer.");
    }
}

public sealed class CreateAnswerRequestValidator : AbstractValidator<CreateAnswerRequest>
{
    public CreateAnswerRequestValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Answer body is required.")
            .MinimumLength(5).WithMessage("Answer body must be at least 5 characters.")
            .MaximumLength(50000).WithMessage("Answer body must not exceed 50000 characters.")
            .Must(QuestionTextRules.NotContainScript).WithMessage("Answer body must not contain dangerous scripts.");
    }
}

public sealed class CreateAnswerCommandValidator : AbstractValidator<CreateAnswerCommand>
{
    public CreateAnswerCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.QuestionId)
            .GreaterThan(0).WithMessage("QuestionId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new CreateAnswerRequestValidator());
    }
}

public sealed class UpdateAnswerRequestValidator : AbstractValidator<UpdateAnswerRequest>
{
    public UpdateAnswerRequestValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Answer body is required.")
            .MinimumLength(5).WithMessage("Answer body must be at least 5 characters.")
            .MaximumLength(50000).WithMessage("Answer body must not exceed 50000 characters.")
            .Must(QuestionTextRules.NotContainScript).WithMessage("Answer body must not contain dangerous scripts.");
    }
}

public sealed class UpdateAnswerCommandValidator : AbstractValidator<UpdateAnswerCommand>
{
    public UpdateAnswerCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.QuestionId)
            .GreaterThan(0).WithMessage("QuestionId must be a positive integer.");

        RuleFor(x => x.AnswerId)
            .GreaterThan(0).WithMessage("AnswerId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new UpdateAnswerRequestValidator());
    }
}

public sealed class DeleteAnswerCommandValidator : AbstractValidator<DeleteAnswerCommand>
{
    public DeleteAnswerCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.QuestionId)
            .GreaterThan(0).WithMessage("QuestionId must be a positive integer.");

        RuleFor(x => x.AnswerId)
            .GreaterThan(0).WithMessage("AnswerId must be a positive integer.");
    }
}

public sealed class MarkBestAnswerCommandValidator : AbstractValidator<MarkBestAnswerCommand>
{
    public MarkBestAnswerCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.QuestionId)
            .GreaterThan(0).WithMessage("QuestionId must be a positive integer.");

        RuleFor(x => x.AnswerId)
            .GreaterThan(0).WithMessage("AnswerId must be a positive integer.");
    }
}

public sealed class UnmarkBestAnswerCommandValidator : AbstractValidator<UnmarkBestAnswerCommand>
{
    public UnmarkBestAnswerCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.QuestionId)
            .GreaterThan(0).WithMessage("QuestionId must be a positive integer.");
    }
}

public sealed class CreateCommentRequestValidator : AbstractValidator<CreateCommentRequest>
{
    public CreateCommentRequestValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Comment body is required.")
            .MaximumLength(2000).WithMessage("Comment body must not exceed 2000 characters.")
            .Must(QuestionTextRules.NotContainScript).WithMessage("Comment body must not contain script injection.");

        When(x => x.ParentCommentId.HasValue, () =>
        {
            RuleFor(x => x.ParentCommentId!.Value)
                .GreaterThan(0).WithMessage("ParentCommentId must be a positive integer.");
        });
    }
}

public sealed class CreateCommentCommandValidator : AbstractValidator<CreateCommentCommand>
{
    public CreateCommentCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x)
            .Must(x => x.QuestionId.HasValue || x.AnswerId.HasValue)
            .WithMessage("Either QuestionId or AnswerId must be provided.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new CreateCommentRequestValidator());
    }
}

public sealed class UpdateCommentRequestValidator : AbstractValidator<UpdateCommentRequest>
{
    public UpdateCommentRequestValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Comment body is required.")
            .MaximumLength(2000).WithMessage("Comment body must not exceed 2000 characters.")
            .Must(QuestionTextRules.NotContainScript).WithMessage("Comment body must not contain script injection.");
    }
}

public sealed class UpdateCommentCommandValidator : AbstractValidator<UpdateCommentCommand>
{
    public UpdateCommentCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.CommentId)
            .GreaterThan(0).WithMessage("CommentId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new UpdateCommentRequestValidator());
    }
}

public sealed class DeleteCommentCommandValidator : AbstractValidator<DeleteCommentCommand>
{
    public DeleteCommentCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.CommentId)
            .GreaterThan(0).WithMessage("CommentId must be a positive integer.");
    }
}
