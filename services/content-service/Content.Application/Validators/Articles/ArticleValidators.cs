using System.Text;
using Content.Application.DTOs.Articles;
using Content.Application.Features.Commands.Articles;
using Content.Application.Features.Commands.News;
using Content.Application.Features.Queries.Articles;
using FluentValidation;

namespace Content.Application.Validators.Articles;

// Bộ kiểm tra hợp lệ cho payload bài viết/tin tức (tiêu đề, nội dung, ảnh bìa, thẻ).
public sealed class ArticleRequestValidator : AbstractValidator<ArticleRequest>
{
    public ArticleRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300).Must(x => x is null || !x.Contains('\0'));
        RuleFor(x => x.Summary).MaximumLength(1000).Must(x => x is null || !x.Contains('\0'));
        RuleFor(x => x.Content).NotEmpty().Must(x => x is null || Encoding.UTF8.GetByteCount(x) <= 256_000)
            .WithMessage("Content must be at most 256000 UTF-8 bytes.").Must(x => x is null || !x.Contains('\0'));
        RuleFor(x => x.CoverImageUrl).MaximumLength(1000).Must(x => string.IsNullOrWhiteSpace(x) || SafeUrl(x))
            .WithMessage("CoverImageUrl must be an absolute HTTP(S) URL without credentials.");
        RuleFor(x => x.Status).Must(x => x is "DRAFT" or "PUBLISHED");
        RuleFor(x => x.SemanticTagIds).Must(x => x is null || (x.Length <= 10 && x.All(id => id > 0) && x.Distinct().Count() == x.Length))
            .WithMessage("Provide at most 10 distinct positive SemanticTagIds.");
    }
    public static bool SafeUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme is "http" or "https" && !string.IsNullOrEmpty(uri.Host) && string.IsNullOrEmpty(uri.UserInfo);
}

// Bộ kiểm tra hợp lệ cho lệnh tạo bài viết mới.
public sealed class CreateArticleValidator : AbstractValidator<CreateArticleCommand>
{
    public CreateArticleValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.Article).NotNull().SetValidator(new ArticleRequestValidator());
    }
}

// Bộ kiểm tra hợp lệ cho lệnh cập nhật bài viết.
public sealed class UpdateArticleValidator : AbstractValidator<UpdateArticleCommand>
{
    public UpdateArticleValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.ArticleId).GreaterThan(0);
        RuleFor(x => x.Version).GreaterThan(0u);
        RuleFor(x => x.Article).NotNull().SetValidator(new ArticleRequestValidator());
    }
}

// Bộ kiểm tra hợp lệ cho lệnh xóa mềm bài viết.
public sealed class DeleteArticleValidator : AbstractValidator<DeleteArticleCommand>
{
    public DeleteArticleValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.ArticleId).GreaterThan(0);
        RuleFor(x => x.Version).GreaterThan(0u);
    }
}
// Bộ kiểm tra hợp lệ cho truy vấn chi tiết bài viết.
public sealed class GetArticleValidator : AbstractValidator<GetArticleQuery>
{
    public GetArticleValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.ArticleId).GreaterThan(0);
    }
}
// Bộ kiểm tra hợp lệ cho truy vấn danh sách bài viết.
public sealed class GetArticlesValidator : AbstractValidator<GetArticlesQuery>
{
    public GetArticlesValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.PageNumber).InclusiveBetween(1, 100_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(200).Must(x => x is null || !x.Contains('\0'));
        RuleFor(x => x.AuthorUserId).GreaterThan(0).When(x => x.AuthorUserId.HasValue);
        RuleFor(x => x.SemanticTagId).GreaterThan(0).When(x => x.SemanticTagId.HasValue);
        RuleFor(x => x.Status).Must(x => x is null or "DRAFT" or "PUBLISHED");
        RuleFor(x => x).Must(x => x.Status != "DRAFT" || x.Mine).WithMessage("Draft filtering requires mine=true.");
        RuleFor(x => x).Must(x => !x.Mine || x.AuthorUserId is null || x.AuthorUserId == x.UserId)
            .WithMessage("mine=true cannot be combined with a different author.");
    }
}
