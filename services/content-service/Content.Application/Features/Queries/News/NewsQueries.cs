using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Queries.News;

public sealed record GetNewsItemQuery(long? StaffId, long ArticleId) : IRequest<ArticleDto>;
public sealed record GetNewsListQuery(long? StaffId, string? Search = null,
    long? SemanticTagId = null, bool Mine = false, string? Status = null,
    int PageNumber = 1, int PageSize = 20) : IRequest<ArticlePage>;
