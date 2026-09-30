using Content.Application.DTOs.Articles;
using Content.Application.Features.Queries.Articles;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

public interface IArticleRepository
{
    Task<Article?> FindAsync(long id, CancellationToken ct);
    Task<ArticlePage> ListAsync(GetArticlesQuery query, CancellationToken ct);
    void Add(Article article);
    Task SaveAsync(Article article, CancellationToken ct);
}

public interface IRichTextSanitizer
{
    string Sanitize(string html);
    bool HasContent(string html);
}
