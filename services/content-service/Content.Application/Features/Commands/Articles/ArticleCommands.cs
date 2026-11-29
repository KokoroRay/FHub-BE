using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Commands.Articles;

// Lệnh tạo bài viết mới cho người dùng.
public sealed record CreateArticleCommand(long UserId, ArticleRequest Article) : IRequest<ArticleDto>;
// Lệnh cập nhật bài viết hiện có với kiểm soát xung đột phiên bản (ETag).
public sealed record UpdateArticleCommand(long UserId, long ArticleId, uint Version, ArticleRequest Article) : IRequest<ArticleDto>;
// Lệnh xóa mềm bài viết hiện có với kiểm soát xung đột phiên bản (ETag).
public sealed record DeleteArticleCommand(long UserId, long ArticleId, uint Version) : IRequest;
