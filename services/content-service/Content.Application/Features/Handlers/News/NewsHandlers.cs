using Content.Application.DTOs.Articles;
using Content.Application.Features.Commands.News;
using Content.Application.Features.Queries.Articles;
using Content.Application.Features.Queries.News;
using Content.Application.Interfaces;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Handlers.News;

public sealed class NewsHandlers(IArticleRepository repository, IRichTextSanitizer sanitizer, TimeProvider clock) :
    IRequestHandler<CreateNewsCommand, ArticleDto>,
    IRequestHandler<UpdateNewsCommand, ArticleDto>,
    IRequestHandler<DeleteNewsCommand>,
    IRequestHandler<GetNewsItemQuery, ArticleDto>,
    IRequestHandler<GetNewsListQuery, ArticlePage>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    public async Task<ArticleDto> Handle(CreateNewsCommand request, CancellationToken ct)
    {
        // Gắn cứng ArticleType = "NEWS" và gán StaffId vào cột AuthorStaffId (do News chỉ dành cho Staff tạo)
        var article = new Article { AuthorStaffId = request.StaffId, ArticleType = "NEWS", CreatedAt = Now, UpdatedAt = Now };
        Apply(article, request.Article);
        repository.Add(article);
        await repository.SaveAsync(article, ct);
        return Map(article);
    }

    public async Task<ArticleDto> Handle(UpdateNewsCommand request, CancellationToken ct)
    {
        // Yêu cầu phải là tác giả của News (cùng StaffId) và đúng version ETag (chống ghi đè đồng thời)
        var article = await Owned(request.ArticleId, request.StaffId, request.Version, ct);
        if (article.Status is not ("DRAFT" or "PUBLISHED"))
            throw new ArticleException("ARTICLE_LOCKED", "This news cannot be edited in its current moderation state.");
        if (article.Status == "PUBLISHED" && request.Article.Status == "DRAFT")
            throw new ArticleException("INVALID_TRANSITION", "A published news cannot be changed back to draft.");
        Apply(article, request.Article);
        await repository.SaveAsync(article, ct);
        return Map(article);
    }

    public async Task Handle(DeleteNewsCommand request, CancellationToken ct)
    {
        // Xác minh chủ sở hữu rồi xóa mềm (Soft-Delete) bằng cách set DeletedAt
        var article = await Owned(request.ArticleId, request.StaffId, request.Version, ct);
        article.DeletedAt = Now;
        article.UpdatedAt = Now;
        await repository.SaveAsync(article, ct);
    }

    public async Task<ArticleDto> Handle(GetNewsItemQuery request, CancellationToken ct)
    {
        var article = await Find(request.ArticleId, ct);
        // Chỉ cho phép xem PUBLISHED, trừ khi tác giả đang xem bản DRAFT của chính mình
        if (article.Status != "PUBLISHED" && !(article.Status == "DRAFT" && request.StaffId.HasValue && article.AuthorStaffId == request.StaffId.Value))
            throw Missing();
        // Also protect reads of legacy HTML stored before the sanitizer existed.
        return Map(article) with { Content = sanitizer.Sanitize(article.Content) };
    }

    public Task<ArticlePage> Handle(GetNewsListQuery request, CancellationToken ct)
    {
        // Chuyển Request sang Query chung của DB, truyền chặt ArticleType = "NEWS" để không lọt Article vào List
        var query = new GetArticlesQuery(0, request.Search, null, request.SemanticTagId, request.Mine, request.Status, request.PageNumber, request.PageSize, "NEWS") 
        { 
            AuthorStaffId = request.Mine ? request.StaffId : null
        };
        return repository.ListAsync(query, ct);
    }

    private async Task<Article> Find(long id, CancellationToken ct)
    {
        var article = await repository.FindAsync(id, ct);
        // Ngăn chặn lấy chéo qua lại giữa Article (của Student) và News (của Staff)
        return article is null || article.DeletedAt.HasValue || article.ArticleType != "NEWS" ? throw Missing() : article;
    }

    private async Task<Article> Owned(long id, long staffId, uint version, CancellationToken ct)
    {
        var article = await Find(id, ct);
        if (article.AuthorStaffId != staffId)
            throw new ArticleException("FORBIDDEN", "Only the author can change this news.");
        if (article.Version != version)
            throw new ArticleException("VERSION_CONFLICT", "The news changed. Reload it before retrying.");
        return article;
    }

    private void Apply(Article article, ArticleRequest request)
    {
        var html = sanitizer.Sanitize(request.Content);
        if (!sanitizer.HasContent(html))
            throw new ArticleException("INVALID_CONTENT", "Content must contain readable text or a valid image after sanitization.");
        var ids = request.SemanticTagIds ?? [];
        article.Title = request.Title.Trim();
        article.Summary = string.IsNullOrWhiteSpace(request.Summary) ? null : request.Summary.Trim();
        article.Content = html;
        article.CoverImageUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        article.Status = request.Status;
        if (request.Status == "PUBLISHED") article.PublishedAt ??= Now;
        article.UpdatedAt = Now;
        
        // Removed AuthorUserId as Staff is assigning
        long assignedBy = article.AuthorStaffId ?? 0;
        foreach (var tag in article.ContentTags.Where(t => !ids.Contains(t.SemanticTagId)).ToArray())
            article.ContentTags.Remove(tag);
        foreach (var id in ids.Where(id => article.ContentTags.All(t => t.SemanticTagId != id)))
            article.ContentTags.Add(new ContentTag { SemanticTagId = id, AssignedByUserId = assignedBy, AssignedAt = Now });
    }

    private static ArticleException Missing() => new("NOT_FOUND", "News not found.");
    private static ArticleDto Map(Article a) => new(a.ArticleId, a.AuthorUserId, a.Title, a.Summary,
        a.Content, a.CoverImageUrl, a.Status, a.AreCommentsLocked, a.PublishedAt, a.CreatedAt,
        a.UpdatedAt, a.Version, a.ContentTags.Select(t => t.SemanticTagId).Order().ToArray(),
        a.AuthorStaffId, a.ArticleType);
}
