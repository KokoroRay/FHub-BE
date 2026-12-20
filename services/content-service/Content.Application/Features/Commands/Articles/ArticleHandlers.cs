using Content.Application.DTOs.Articles;
using Content.Application.Features.Queries.Articles;
using Content.Application.Interfaces;
using Content.Application.Services;
using Content.Domain.Entities;
using Content.Domain.Exceptions;
using Content.Application.DTOs.Moderation;
using MediatR;

namespace Content.Application.Features.Commands.Articles;

// Xử lý toàn bộ lệnh và truy vấn CRUD cho bài viết (ARTICLE), bao gồm kiểm duyệt AI, đồng bộ thẻ và dọn tệp ảnh.
public sealed class ArticleHandlers(IArticleRepository repository, IRichTextSanitizer sanitizer,
    TimeProvider clock, IContentModerationService? moderationService = null, IFileStorageService? fileStorage = null) :
    IRequestHandler<CreateArticleCommand, ArticleDto>,
    IRequestHandler<UpdateArticleCommand, ArticleDto>,
    IRequestHandler<DeleteArticleCommand>,
    IRequestHandler<GetArticleQuery, ArticleDto>,
    IRequestHandler<GetArticlesQuery, ArticlePage>
{
    private DateTime Now => DateTime.SpecifyKind(clock.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    // Tạo bài viết mới và chạy kiểm duyệt AI nếu đăng công khai (PUBLISHED).
    public async Task<ArticleDto> Handle(CreateArticleCommand request, CancellationToken ct)
    {
        // Áp dụng dữ liệu, làm sạch HTML, đồng bộ thẻ và lưu bài viết ban đầu
        var article = new Article { AuthorUserId = request.UserId, CreatedAt = Now, UpdatedAt = Now };
        Apply(article, request.Article);
        var requestedPublished = article.Status == "PUBLISHED";
        if (moderationService != null && requestedPublished)
        {
            article.Status = "PENDING_REVIEW";
        }
        repository.Add(article);
        await repository.SaveAsync(article, ct);

        // Chạy kiểm duyệt AI tự động cho bài viết xuất bản công khai
        if (moderationService != null && requestedPublished)
        {
            var scan = await moderationService.ScanAndModerateAsync(new ContentScanRequest(
                TargetType: "ARTICLE",
                TargetId: article.ArticleId,
                AuthorUserId: request.UserId,
                Title: article.Title,
                Content: article.Content,
                ImageUrl: article.CoverImageUrl
            ), ct);

            // Nếu vi phạm nặng: đánh dấu từ chối/xóa mềm, dọn ảnh đính kèm và báo lỗi cho người dùng
            if (scan.Action == "AUTO_REJECT")
            {
                article.Status = "REJECTED";
                article.DeletedAt = Now;
                if (fileStorage != null)
                {
                    if (!string.IsNullOrWhiteSpace(article.CoverImageUrl))
                    {
                        var coverKey = StorageUrlHelper.ExtractStorageKey(article.CoverImageUrl);
                        if (!string.IsNullOrWhiteSpace(coverKey))
                        {
                            try { await fileStorage.DeleteFileAsync(coverKey, ct); } catch {}
                        }
                    }
                    var keys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(article.Content);
                    foreach (var key in keys)
                    {
                        try { await fileStorage.DeleteFileAsync(key, ct); } catch {}
                    }
                }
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
            else
            {
                article.Status = "PUBLISHED";
                await repository.SaveAsync(article, ct);
            }
        }

        return Map(article);
    }

    // Cập nhật bài viết với kiểm soát xung đột ETag (Version) và dọn ảnh cũ không còn sử dụng.
    public async Task<ArticleDto> Handle(UpdateArticleCommand request, CancellationToken ct)
    {
        // Kiểm tra quyền tác giả, khớp ETag Version và tính hợp lệ của chuyển đổi trạng thái
        var article = await Owned(request.ArticleId, request.UserId, request.Version, ct);
        if (article.Status is not ("DRAFT" or "PUBLISHED"))
            throw new ArticleException("ARTICLE_LOCKED", "This article cannot be edited in its current moderation state.");
        if (article.Status == "PUBLISHED" && request.Article.Status == "DRAFT")
            throw new ArticleException("INVALID_TRANSITION", "A published article cannot be changed back to draft.");

        var oldCover = article.CoverImageUrl;
        var oldContent = article.Content;

        // Cập nhật nội dung, thẻ ngữ nghĩa và lưu thay đổi
        Apply(article, request.Article);
        await repository.SaveAsync(article, ct);

        if (moderationService != null && article.Status == "PUBLISHED")
        {
            var scan = await moderationService.ScanAndModerateAsync(new ContentScanRequest(
                TargetType: "ARTICLE",
                TargetId: article.ArticleId,
                AuthorUserId: request.UserId,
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

        // Xóa ảnh bìa cũ hoặc ảnh trong Markdown đã bị gỡ bỏ khỏi bài viết
        if (fileStorage != null)
        {
            if (!string.IsNullOrWhiteSpace(oldCover) && oldCover != article.CoverImageUrl)
            {
                var oldKey = StorageUrlHelper.ExtractStorageKey(oldCover);
                if (!string.IsNullOrWhiteSpace(oldKey))
                {
                    try { await fileStorage.DeleteFileAsync(oldKey, ct); } catch {}
                }
            }

            var oldKeys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(oldContent);
            var newKeys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(article.Content);
            foreach (var removedKey in oldKeys.Where(k => !newKeys.Contains(k)))
            {
                try { await fileStorage.DeleteFileAsync(removedKey, ct); } catch {}
            }
        }

        return Map(article);
    }

    // Xóa mềm bài viết và dọn sạch các tệp ảnh liên quan trên bộ lưu trữ.
    public async Task Handle(DeleteArticleCommand request, CancellationToken ct)
    {
        var article = await Owned(request.ArticleId, request.UserId, request.Version, ct);
        article.DeletedAt = Now;
        article.UpdatedAt = Now;
        await repository.SaveAsync(article, ct);

        // Dọn ảnh bìa và các ảnh nhúng trong nội dung bài viết
        if (fileStorage != null)
        {
            if (!string.IsNullOrWhiteSpace(article.CoverImageUrl))
            {
                var coverKey = StorageUrlHelper.ExtractStorageKey(article.CoverImageUrl);
                if (!string.IsNullOrWhiteSpace(coverKey))
                {
                    try { await fileStorage.DeleteFileAsync(coverKey, ct); } catch {}
                }
            }

            var keys = StorageUrlHelper.ExtractStorageKeysFromMarkdown(article.Content);
            foreach (var key in keys)
            {
                try { await fileStorage.DeleteFileAsync(key, ct); } catch {}
            }
        }
    }

    // Lấy chi tiết một bài viết (chỉ tác giả mới được xem bài DRAFT của mình).
    public async Task<ArticleDto> Handle(GetArticleQuery request, CancellationToken ct)
    {
        var article = await Find(request.ArticleId, ct);
        if (article.Status != "PUBLISHED" && !(article.Status == "DRAFT" && article.AuthorUserId == request.UserId))
            throw Missing();
        // Làm sạch lại HTML khi đọc để bảo vệ cả các bài viết cũ lưu trước khi có sanitizer
        return Map(article) with { Content = sanitizer.Sanitize(article.Content) };
    }

    // Lấy danh sách bài viết có phân trang và bộ lọc.
    public Task<ArticlePage> Handle(GetArticlesQuery request, CancellationToken ct) => repository.ListAsync(request, ct);

    private async Task<Article> Find(long id, CancellationToken ct)
    {
        var article = await repository.FindAsync(id, ct);
        return article is null || article.DeletedAt.HasValue || article.ArticleType != "ARTICLE" ? throw Missing() : article;
    }

    private async Task<Article> Owned(long id, long userId, uint version, CancellationToken ct)
    {
        var article = await Find(id, ct);
        if (article.AuthorUserId != userId)
            throw new ArticleException("FORBIDDEN", "Only the author can change this article.");
        if (article.Version != version)
            throw new ArticleException("VERSION_CONFLICT", "The article changed. Reload it before retrying.");
        return article;
    }

    // Áp dụng dữ liệu từ request vào thực thể Article, làm sạch HTML và đồng bộ danh sách thẻ ngữ nghĩa.
    private void Apply(Article article, ArticleRequest request)
    {
        var html = sanitizer.Sanitize(request.Content);
        if (!sanitizer.HasContent(html))
            throw new ArticleException("INVALID_CONTENT", "Content must contain readable text or a valid image after sanitization.");
        var ids = request.SemanticTagIds ?? [];
        // Các ID liên dịch vụ là tham chiếu logic trong DB_V3; tính năng này chỉ quản lý liên kết thẻ của bài viết
        article.Title = request.Title.Trim();
        article.Summary = string.IsNullOrWhiteSpace(request.Summary) ? null : request.Summary.Trim();
        article.Content = html;
        article.CoverImageUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        article.Status = request.Status;
        if (request.Status == "PUBLISHED") article.PublishedAt ??= Now;
        article.UpdatedAt = Now;
        // Đồng bộ danh sách thẻ: gỡ thẻ không còn trong yêu cầu và thêm thẻ mới
        foreach (var tag in article.ContentTags.Where(t => !ids.Contains(t.SemanticTagId)).ToArray())
            article.ContentTags.Remove(tag);
        foreach (var id in ids.Where(id => article.ContentTags.All(t => t.SemanticTagId != id)))
            article.ContentTags.Add(new ContentTag { SemanticTagId = id, AssignedByUserId = article.AuthorUserId, AssignedAt = Now });
    }

    private static ArticleException Missing() => new("NOT_FOUND", "Article not found.");
    private static ArticleDto Map(Article a) => new(a.ArticleId, a.AuthorUserId, a.Title, a.Summary,
        a.Content, a.CoverImageUrl, a.Status, a.AreCommentsLocked, a.PublishedAt, a.CreatedAt,
        a.UpdatedAt, a.Version, a.ContentTags.Select(t => t.SemanticTagId).Order().ToArray(),
        a.AuthorStaffId, a.ArticleType);
}
