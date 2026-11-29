using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Queries.Articles;

// Truy vấn chi tiết một bài viết theo ID.
public sealed record GetArticleQuery(long UserId, long ArticleId) : IRequest<ArticleDto>;
// Truy vấn danh sách bài viết có phân trang và bộ lọc.
public sealed record GetArticlesQuery(long UserId, string? Search = null, long? AuthorUserId = null,
    long? SemanticTagId = null, bool Mine = false, string? Status = null,
    int PageNumber = 1, int PageSize = 20, string ArticleType = "ARTICLE", long? AuthorStaffId = null) : IRequest<ArticlePage>;
