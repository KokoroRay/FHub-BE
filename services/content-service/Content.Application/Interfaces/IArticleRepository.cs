using Content.Application.DTOs.Articles;
using Content.Application.Features.Queries.Articles;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

// Giao diện kho lưu trữ bài viết và tin tức.
public interface IArticleRepository
{
    Task<Article?> FindAsync(long id, CancellationToken ct);
    Task<ArticlePage> ListAsync(GetArticlesQuery query, CancellationToken ct);
    void Add(Article article);
    Task SaveAsync(Article article, CancellationToken ct);
}

// Giao diện làm sạch và kiểm tra nội dung HTML rich-text để chống XSS.
public interface IRichTextSanitizer
{
    string Sanitize(string html);
    bool HasContent(string html);
}
