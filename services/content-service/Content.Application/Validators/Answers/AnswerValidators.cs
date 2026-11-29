using Content.Application.Features.Commands.Answers;
using Content.Application.Features.Queries.Answers;
using FluentValidation;

namespace Content.Application.Validators.Answers;

// Bộ kiểm tra hợp lệ cho lệnh tạo câu trả lời của Alumni Expert.
public sealed class CreateExpertAnswerValidator : AbstractValidator<CreateExpertAnswerCommand>
{
    public CreateExpertAnswerValidator()
    {
        RuleFor(x => x.AuthorUserId)
            .GreaterThan(0)
            .WithMessage("AuthorUserId must be a positive integer.");

        RuleFor(x => x.QuestionId)
            .GreaterThan(0)
            .WithMessage("QuestionId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull()
            .WithMessage("Answer request payload is required.");

        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request)
                .Custom((req, ctx) =>
                {
                    if (!AnswerTextRules.IsAnswerBodyValid(req.Body, req.IsAnonymous, out var err))
                        ctx.AddFailure(nameof(CreateExpertAnswerCommand.Request.Body), err);
                });
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh cập nhật câu trả lời của Alumni Expert.
public sealed class UpdateExpertAnswerValidator : AbstractValidator<UpdateExpertAnswerCommand>
{
    public UpdateExpertAnswerValidator()
    {
        RuleFor(x => x.RequestingUserId).GreaterThan(0);
        RuleFor(x => x.QuestionId).GreaterThan(0);
        RuleFor(x => x.AnswerId).GreaterThan(0);
        RuleFor(x => x.Request).NotNull().WithMessage("Answer update payload is required.");

        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request)
                .Custom((req, ctx) =>
                {
                    if (!AnswerTextRules.IsAnswerBodyValid(req.Body, req.IsAnonymous, out var err))
                        ctx.AddFailure(nameof(UpdateExpertAnswerCommand.Request.Body), err);
                });
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh xóa mềm câu trả lời của Alumni Expert.
public sealed class DeleteExpertAnswerValidator : AbstractValidator<DeleteExpertAnswerCommand>
{
    public DeleteExpertAnswerValidator()
    {
        RuleFor(x => x.RequestingUserId).GreaterThan(0);
        RuleFor(x => x.QuestionId).GreaterThan(0);
        RuleFor(x => x.AnswerId).GreaterThan(0);
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn danh sách câu trả lời theo câu hỏi.
public sealed class GetQuestionAnswersValidator : AbstractValidator<GetQuestionAnswersQuery>
{
    public GetQuestionAnswersValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.QuestionId).GreaterThan(0);
        RuleFor(x => x.PageNumber).InclusiveBetween(1, 100_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn chi tiết câu trả lời.
public sealed class GetAnswerDetailValidator : AbstractValidator<GetAnswerDetailQuery>
{
    public GetAnswerDetailValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.QuestionId).GreaterThan(0);
        RuleFor(x => x.AnswerId).GreaterThan(0);
    }
}

// Bộ kiểm tra hợp lệ cho lệnh tạo câu hỏi mới.
public sealed class CreateQuestionValidator : AbstractValidator<CreateQuestionCommand>
{
    public CreateQuestionValidator()
    {
        RuleFor(x => x.AuthorUserId).GreaterThan(0);
        RuleFor(x => x.Request).NotNull().WithMessage("Question request payload is required.");

        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.Title).Custom((title, ctx) =>
            {
                if (!AnswerTextRules.IsQuestionTitleValid(title, out var err))
                    ctx.AddFailure(nameof(CreateQuestionCommand.Request.Title), err);
            });

            RuleFor(x => x.Request.Body).Custom((body, ctx) =>
            {
                if (!AnswerTextRules.IsAnswerBodyValid(body, isAnonymous: false, out var err))
                    ctx.AddFailure(nameof(CreateQuestionCommand.Request.Body), err);
            });

            RuleFor(x => x.Request.CourseId).GreaterThan(0).When(x => x.Request.CourseId.HasValue);

            RuleFor(x => x.Request.SemanticTagIds)
                .Must(tags => tags is null || (tags.Length <= 10 && tags.All(id => id > 0) && tags.Distinct().Count() == tags.Length))
                .WithMessage("Provide at most 10 distinct positive SemanticTagIds.");
        });
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn chi tiết câu hỏi.
public sealed class GetQuestionDetailValidator : AbstractValidator<GetQuestionDetailQuery>
{
    public GetQuestionDetailValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.QuestionId).GreaterThan(0);
    }
}

