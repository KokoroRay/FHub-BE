using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Queries.Articles;

public sealed record GetAlumniArticleQuery(long UserId, long ArticleId) : IRequest<ArticleDto>;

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

