using Content.Application.Features.Commands.Articles;
using Content.Application.Features.Queries.Articles;
using FluentValidation;

namespace Content.Application.Validators.Articles;

// Bộ kiểm tra hợp lệ cho lệnh tạo bài viết Career/Industry của Cựu sinh viên.
public sealed class CreateAlumniArticleValidator : AbstractValidator<CreateAlumniArticleCommand>
{
    public CreateAlumniArticleValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.Article).NotNull().WithMessage("Article request payload is required.");

        When(x => x.Article is not null, () =>
        {
            RuleFor(x => x.Article.Title).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.IsTitleValid(val, out var err))
                    ctx.AddFailure(nameof(CreateAlumniArticleCommand.Article.Title), err);
            });

            RuleFor(x => x.Article.Summary).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.IsSummaryValid(val, out var err))
                    ctx.AddFailure(nameof(CreateAlumniArticleCommand.Article.Summary), err);
            });

            RuleFor(x => x.Article.Content).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.IsRawContentValid(val, out var err))
                    ctx.AddFailure(nameof(CreateAlumniArticleCommand.Article.Content), err);
            });

            RuleFor(x => x.Article.CoverImageUrl).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.IsCoverImageUrlValid(val, out var err))
                    ctx.AddFailure(nameof(CreateAlumniArticleCommand.Article.CoverImageUrl), err);
            });

            RuleFor(x => x.Article.Status).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.IsStatusValid(val, out var err))
                    ctx.AddFailure(nameof(CreateAlumniArticleCommand.Article.Status), err);
            });

            RuleFor(x => x.Article.ArticleType).Custom((val, ctx) =>
            {
                var rawType = string.IsNullOrWhiteSpace(val) ? "INDUSTRY_ARTICLE" : val;
                if (!AlumniArticleTextRules.IsArticleTypeValid(rawType, out var err))
                    ctx.AddFailure(nameof(CreateAlumniArticleCommand.Article.ArticleType), err);
            });

            RuleFor(x => x.Article.SemanticTagIds).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.AreSemanticTagsValid(val, out var err))
                    ctx.AddFailure(nameof(CreateAlumniArticleCommand.Article.SemanticTagIds), err);
            });
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh cập nhật bài viết Career/Industry của Cựu sinh viên.
public sealed class UpdateAlumniArticleValidator : AbstractValidator<UpdateAlumniArticleCommand>
{
    public UpdateAlumniArticleValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.ArticleId).GreaterThan(0);
        RuleFor(x => x.Version).GreaterThan(0u);
        RuleFor(x => x.Article).NotNull().WithMessage("Article request payload is required.");

        When(x => x.Article is not null, () =>
        {
            RuleFor(x => x.Article.Title).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.IsTitleValid(val, out var err))
                    ctx.AddFailure(nameof(UpdateAlumniArticleCommand.Article.Title), err);
            });

            RuleFor(x => x.Article.Summary).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.IsSummaryValid(val, out var err))
                    ctx.AddFailure(nameof(UpdateAlumniArticleCommand.Article.Summary), err);
            });

            RuleFor(x => x.Article.Content).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.IsRawContentValid(val, out var err))
                    ctx.AddFailure(nameof(UpdateAlumniArticleCommand.Article.Content), err);
            });

            RuleFor(x => x.Article.CoverImageUrl).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.IsCoverImageUrlValid(val, out var err))
                    ctx.AddFailure(nameof(UpdateAlumniArticleCommand.Article.CoverImageUrl), err);
            });

            RuleFor(x => x.Article.Status).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.IsStatusValid(val, out var err))
                    ctx.AddFailure(nameof(UpdateAlumniArticleCommand.Article.Status), err);
            });

            RuleFor(x => x.Article.ArticleType).Custom((val, ctx) =>
            {
                var rawType = string.IsNullOrWhiteSpace(val) ? "INDUSTRY_ARTICLE" : val;
                if (!AlumniArticleTextRules.IsArticleTypeValid(rawType, out var err))
                    ctx.AddFailure(nameof(UpdateAlumniArticleCommand.Article.ArticleType), err);
            });

            RuleFor(x => x.Article.SemanticTagIds).Custom((val, ctx) =>
            {
                if (!AlumniArticleTextRules.AreSemanticTagsValid(val, out var err))
                    ctx.AddFailure(nameof(UpdateAlumniArticleCommand.Article.SemanticTagIds), err);
            });
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh xóa mềm bài viết của Cựu sinh viên.
public sealed class DeleteAlumniArticleValidator : AbstractValidator<DeleteAlumniArticleCommand>
{
    public DeleteAlumniArticleValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.ArticleId).GreaterThan(0);
        RuleFor(x => x.Version).GreaterThan(0u);
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn chi tiết bài viết của Cựu sinh viên.
public sealed class GetAlumniArticleValidator : AbstractValidator<GetAlumniArticleQuery>
{
    public GetAlumniArticleValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.ArticleId).GreaterThan(0);
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn danh sách bài viết của Cựu sinh viên.
public sealed class GetAlumniArticlesValidator : AbstractValidator<GetAlumniArticlesQuery>
{
    public GetAlumniArticlesValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.PageNumber).InclusiveBetween(1, 100_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search)
            .MaximumLength(200)
            .Must(x => x is null || (AlumniArticleTextRules.NotContainControlCharacters(x, false)
                                     && AlumniArticleTextRules.NotContainHtmlOrScript(x)
                                     && AlumniArticleTextRules.NotContainDangerousSqlKeywords(x)))
            .WithMessage("Search contains invalid or dangerous characters.");
        RuleFor(x => x.AuthorUserId).GreaterThan(0).When(x => x.AuthorUserId.HasValue);
        RuleFor(x => x.SemanticTagId).GreaterThan(0).When(x => x.SemanticTagId.HasValue);
        RuleFor(x => x.Status).Must(x => x is null || AlumniArticleTextRules.AllowedStatuses.Contains(x.Trim()));
        RuleFor(x => x.ArticleType).Must(x => string.IsNullOrWhiteSpace(x) || AlumniArticleTextRules.AllowedArticleTypes.Contains(x.Trim()));
        RuleFor(x => x).Must(x => !string.Equals(x.Status?.Trim(), "DRAFT", StringComparison.OrdinalIgnoreCase) || x.Mine)
            .WithMessage("Draft filtering requires mine=true.");
        RuleFor(x => x).Must(x => !x.Mine || x.AuthorUserId is null || x.AuthorUserId == x.UserId)
            .WithMessage("mine=true cannot be combined with a different author.");
    }
}

