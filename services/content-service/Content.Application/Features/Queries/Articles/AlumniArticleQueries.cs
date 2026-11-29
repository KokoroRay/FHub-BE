using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Queries.Articles;

// Truy vấn chi tiết một bài viết Career/Industry của Cựu sinh viên.
public sealed record GetAlumniArticleQuery(long UserId, long ArticleId) : IRequest<ArticleDto>;

// Truy vấn danh sách bài viết Career/Industry có phân trang và bộ lọc.
public sealed record GetAlumniArticlesQuery(
    long UserId,
    string? Search = null,
    long? AuthorUserId = null,
    long? SemanticTagId = null,
    bool Mine = false,
    string? Status = null,
    int PageNumber = 1,
    int PageSize = 20,
    string? ArticleType = null) : IRequest<ArticlePage>;

