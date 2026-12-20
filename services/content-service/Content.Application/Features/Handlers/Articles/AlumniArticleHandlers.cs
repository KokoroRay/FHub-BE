using Content.Application.DTOs.Articles;
using Content.Application.DTOs.Moderation;
using Content.Application.Features.Commands.Articles;
using Content.Application.Features.Queries.Articles;
using Content.Application.Interfaces;
using Content.Application.Validators.Articles;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using MediatR;

namespace Content.Application.Features.Handlers.Articles;

// Xử lý các bài viết chia sẻ nghề nghiệp và ngành học do cựu sinh viên (Alumni) tạo và quản lý.
// Hỗ trợ ArticleType thuộc { "CAREER_ARTICLE", "INDUSTRY_ARTICLE", "ARTICLE" }.
public sealed class AlumniArticleHandlers(
    IArticleRepository repository,
    IRichTextSanitizer sanitizer,
    TimeProvider clock,
    IContentModerationService? moderationService = null) :
    IRequestHandler<CreateAlumniArticleCommand, ArticleDto>,
    IRequestHandler<UpdateAlumniArticleCommand, ArticleDto>,
    IRequestHandler<DeleteAlumniArticleCommand>,
    IRequestHandler<GetAlumniArticleQuery, ArticleDto>,
    IRequestHandler<GetAlumniArticlesQuery, ArticlePage>
{
    // Lấy thời gian UTC hiện tại ở dạng Unspecified để lưu DB
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    // Tạo bài viết mới cho cựu sinh viên và tự động kiểm duyệt nếu ở trạng thái PUBLISHED
    public async Task<ArticleDto> Handle(CreateAlumniArticleCommand request, CancellationToken ct)
    {
        if (request.UserId <= 0)
            throw new ArticleException("VALIDATION_ERROR", "UserId must be a positive integer.");

        ValidatePayload(request.Article);

        var article = new Article
        {
            AuthorUserId = request.UserId,
            CreatedAt = Now,
            UpdatedAt = Now
        };

        Apply(article, request.Article);
        repository.Add(article);
        await repository.SaveAsync(article, ct);

        if (moderationService != null && article.Status == "PUBLISHED")
        {
            await ModerateAlumniArticleAsync(article, request.UserId, ct);
        }

        return Map(article);
    }

    // Cập nhật bài viết (kiểm tra quyền sở hữu, phiên bản và trạng thái hợp lệ)
    public async Task<ArticleDto> Handle(UpdateAlumniArticleCommand request, CancellationToken ct)
    {
        if (request.UserId <= 0 || request.ArticleId <= 0 || request.Version == 0)
            throw new ArticleException("VALIDATION_ERROR", "UserId, ArticleId, and Version must be positive integers.");

        ValidatePayload(request.Article);

        var article = await Owned(request.ArticleId, request.UserId, request.Version, ct);
        if (article.Status is not ("DRAFT" or "PUBLISHED"))
            throw new ArticleException("ARTICLE_LOCKED", "This article cannot be edited in its current moderation state.");
        if (article.Status == "PUBLISHED" && request.Article.Status.Trim().Equals("DRAFT", StringComparison.OrdinalIgnoreCase))
            throw new ArticleException("INVALID_TRANSITION", "A published article cannot be changed back to draft.");

        Apply(article, request.Article);
        await repository.SaveAsync(article, ct);

        if (moderationService != null && article.Status == "PUBLISHED")
        {
            await ModerateAlumniArticleAsync(article, request.UserId, ct);
        }

        return Map(article);
    }

    // Gọi dịch vụ kiểm duyệt nội dung tự động và cập nhật trạng thái bài viết theo kết quả quét
    private async Task ModerateAlumniArticleAsync(Article article, long userId, CancellationToken ct)
    {
        if (moderationService == null) return;

        var scan = await moderationService.ScanAndModerateAsync(new ContentScanRequest(
            TargetType: "ARTICLE",
            TargetId: article.ArticleId,
            AuthorUserId: userId,
            Title: article.Title,
            Content: article.Content,
            ImageUrl: article.CoverImageUrl
        ), ct);

        if (scan.Action == "AUTO_REJECT")
        {
            article.Status = "REJECTED";
            article.DeletedAt = Now;
            await repository.SaveAsync(article, ct);
            throw new ArticleException("CONTENT_MODERATION_REJECTED", $"{scan.ViolationReason}. Vui lòng gỡ liên kết hoặc chỉnh sửa lại nội dung.");
        }
        else if (scan.Action == "QUARANTINE_SUSPICIOUS")
        {
            article.Status = "REJECTED";
            await repository.SaveAsync(article, ct);
        }
        else if (scan.Action == "QUEUE_MODERATION" || scan.Severity == "SUSPICIOUS")
        {
            article.Status = "PENDING_REVIEW";
            await repository.SaveAsync(article, ct);
        }
    }

    // Xóa mềm bài viết của cựu sinh viên
    public async Task Handle(DeleteAlumniArticleCommand request, CancellationToken ct)
    {
        if (request.UserId <= 0 || request.ArticleId <= 0 || request.Version == 0)
            throw new ArticleException("VALIDATION_ERROR", "UserId, ArticleId, and Version must be positive integers.");

        var article = await Owned(request.ArticleId, request.UserId, request.Version, ct);
        article.DeletedAt = Now;
        article.UpdatedAt = Now;
        await repository.SaveAsync(article, ct);
    }

    // Lấy chi tiết bài viết (chỉ cho xem bản nháp nếu người gọi là tác giả) và làm sạch HTML
    public async Task<ArticleDto> Handle(GetAlumniArticleQuery request, CancellationToken ct)
    {
        if (request.UserId <= 0 || request.ArticleId <= 0)
            throw new ArticleException("VALIDATION_ERROR", "UserId and ArticleId must be positive integers.");

        var article = await Find(request.ArticleId, ct);
        if (article.Status != "PUBLISHED" && !(article.Status == "DRAFT" && article.AuthorUserId == request.UserId))
            throw Missing();

        return Map(article) with { Content = sanitizer.Sanitize(article.Content) };
    }

    // Lấy danh sách bài viết cựu sinh viên có phân trang và lọc theo loại bài viết
    public Task<ArticlePage> Handle(GetAlumniArticlesQuery request, CancellationToken ct)
    {
        var typeFilter = string.IsNullOrWhiteSpace(request.ArticleType)
            ? "ALUMNI_ALL"
            : request.ArticleType.Trim().ToUpperInvariant();

        var query = new GetArticlesQuery(
            request.UserId,
            request.Search,
            request.AuthorUserId,
            request.SemanticTagId,
            request.Mine,
            request.Status?.Trim().ToUpperInvariant(),
            request.PageNumber,
            request.PageSize,
            typeFilter);

        return repository.ListAsync(query, ct);
    }

    // Tìm bài viết hợp lệ thuộc nhóm Alumni (chưa bị xóa mềm)
    private async Task<Article> Find(long id, CancellationToken ct)
    {
        var article = await repository.FindAsync(id, ct);
        return article is null
               || article.DeletedAt.HasValue
               || !AlumniArticleTextRules.AllowedArticleTypes.Contains(article.ArticleType)
            ? throw Missing()
            : article;
    }

    // Kiểm tra quyền tác giả và phiên bản chống xung đột ghi đè (optimistic concurrency)
    private async Task<Article> Owned(long id, long userId, uint version, CancellationToken ct)
    {
        var article = await Find(id, ct);
        if (article.AuthorUserId != userId)
            throw new ArticleException("FORBIDDEN", "Only the author can change this article.");
        if (article.Version != version)
            throw new ArticleException("VERSION_CONFLICT", "The article changed. Reload it before retrying.");
        return article;
    }

    // Kiểm tra dữ liệu đầu vào của payload bài viết
    private static void ValidatePayload(ArticleRequest? req)
    {
        if (req is null)
            throw new ArticleException("VALIDATION_ERROR", "Article request payload is required.");

        if (!AlumniArticleTextRules.IsTitleValid(req.Title, out var titleError))
            throw new ArticleException("VALIDATION_ERROR", titleError);

        if (!AlumniArticleTextRules.IsSummaryValid(req.Summary, out var summaryError))
            throw new ArticleException("VALIDATION_ERROR", summaryError);

        if (!AlumniArticleTextRules.IsRawContentValid(req.Content, out var contentError))
            throw new ArticleException("VALIDATION_ERROR", contentError);

        if (!AlumniArticleTextRules.IsCoverImageUrlValid(req.CoverImageUrl, out var urlError))
            throw new ArticleException("VALIDATION_ERROR", urlError);

        if (!AlumniArticleTextRules.IsStatusValid(req.Status, out var statusError))
            throw new ArticleException("VALIDATION_ERROR", statusError);

        var rawType = string.IsNullOrWhiteSpace(req.ArticleType) ? "INDUSTRY_ARTICLE" : req.ArticleType;
        if (!AlumniArticleTextRules.IsArticleTypeValid(rawType, out var typeError))
            throw new ArticleException("VALIDATION_ERROR", typeError);

        if (!AlumniArticleTextRules.AreSemanticTagsValid(req.SemanticTagIds, out var tagsError))
            throw new ArticleException("VALIDATION_ERROR", tagsError);
    }

    // Làm sạch nội dung HTML và gán toàn bộ dữ liệu từ request vào entity Article
    private void Apply(Article article, ArticleRequest request)
    {
        var html = sanitizer.Sanitize(request.Content);
        if (!sanitizer.HasContent(html))
            throw new ArticleException("INVALID_CONTENT", "Content must contain readable text or a valid image after sanitization.");

        var ids = request.SemanticTagIds ?? [];
        var normalizedStatus = request.Status.Trim().ToUpperInvariant();
        var normalizedType = string.IsNullOrWhiteSpace(request.ArticleType)
            ? "INDUSTRY_ARTICLE"
            : request.ArticleType.Trim().ToUpperInvariant();

        article.Title = AlumniArticleTextRules.NormalizeSingleLine(request.Title);
        article.Summary = string.IsNullOrWhiteSpace(request.Summary) ? null : request.Summary.Trim();
        article.Content = html;
        article.CoverImageUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        article.Status = normalizedStatus;
        article.ArticleType = normalizedType;
        if (normalizedStatus == "PUBLISHED") article.PublishedAt ??= Now;
        article.UpdatedAt = Now;

        // Đồng bộ danh sách thẻ ngữ nghĩa cho bài viết
        foreach (var tag in article.ContentTags.Where(t => !ids.Contains(t.SemanticTagId)).ToArray())
            article.ContentTags.Remove(tag);
        foreach (var id in ids.Where(id => article.ContentTags.All(t => t.SemanticTagId != id)))
            article.ContentTags.Add(new ContentTag { SemanticTagId = id, AssignedByUserId = article.AuthorUserId, AssignedAt = Now });
    }

    // Tạo ngoại lệ khi không tìm thấy bài viết
    private static ArticleException Missing() => new("NOT_FOUND", "Article not found.");

    // Chuyển đổi entity Article sang ArticleDto
    private static ArticleDto Map(Article a) => new(
        a.ArticleId,
        a.AuthorUserId,
        a.Title,
        a.Summary,
        a.Content,
        a.CoverImageUrl,
        a.Status,
        a.AreCommentsLocked,
        a.PublishedAt,
        a.CreatedAt,
        a.UpdatedAt,
        a.Version,
        a.ContentTags.Select(t => t.SemanticTagId).Order().ToArray(),
        a.AuthorStaffId,
        a.ArticleType);
}

