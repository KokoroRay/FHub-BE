using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Commands.Articles;

public sealed record CreateArticleCommand(long UserId, ArticleRequest Article) : IRequest<ArticleDto>;
public sealed record UpdateArticleCommand(long UserId, long ArticleId, uint Version, ArticleRequest Article) : IRequest<ArticleDto>;
public sealed record DeleteArticleCommand(long UserId, long ArticleId, uint Version) : IRequest;
