using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Commands.Articles;

/// <summary>Command: create a new Career or Industry article as an Alumni.</summary>
public sealed record CreateAlumniArticleCommand(long UserId, ArticleRequest Article) : IRequest<ArticleDto>;

/// <summary>Command: update an existing Career or Industry article owned by the Alumni.</summary>
public sealed record UpdateAlumniArticleCommand(long UserId, long ArticleId, uint Version, ArticleRequest Article) : IRequest<ArticleDto>;

/// <summary>Command: soft-delete an existing Career or Industry article owned by the Alumni.</summary>
public sealed record DeleteAlumniArticleCommand(long UserId, long ArticleId, uint Version) : IRequest;

