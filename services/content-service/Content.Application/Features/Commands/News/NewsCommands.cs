using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Commands.News;

public sealed record CreateNewsCommand(long StaffId, ArticleRequest Article) : IRequest<ArticleDto>;
public sealed record UpdateNewsCommand(long StaffId, long ArticleId, uint Version, ArticleRequest Article) : IRequest<ArticleDto>;
public sealed record DeleteNewsCommand(long StaffId, long ArticleId, uint Version) : IRequest;
