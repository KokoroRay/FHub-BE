using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Commands.Articles;

// Lệnh tạo bài viết hướng nghiệp hoặc chia sẻ ngành (Career/Industry) bởi Cựu sinh viên.
public sealed record CreateAlumniArticleCommand(long UserId, ArticleRequest Article) : IRequest<ArticleDto>;

// Lệnh cập nhật bài viết Career/Industry của Cựu sinh viên (kiểm soát phiên bản ETag).
public sealed record UpdateAlumniArticleCommand(long UserId, long ArticleId, uint Version, ArticleRequest Article) : IRequest<ArticleDto>;

// Lệnh xóa mềm bài viết Career/Industry của Cựu sinh viên (kiểm soát phiên bản ETag).
public sealed record DeleteAlumniArticleCommand(long UserId, long ArticleId, uint Version) : IRequest;

