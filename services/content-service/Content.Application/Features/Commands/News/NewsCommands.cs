using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Commands.News;

// Lệnh tạo tin tức mới bởi Đại diện nhà trường (SchoolRepresentative).
public sealed record CreateNewsCommand(long StaffId, ArticleRequest Article) : IRequest<ArticleDto>;
// Lệnh cập nhật tin tức hiện có với kiểm soát phiên bản (ETag).
public sealed record UpdateNewsCommand(long StaffId, long ArticleId, uint Version, ArticleRequest Article) : IRequest<ArticleDto>;
// Lệnh xóa mềm tin tức hiện có với kiểm soát phiên bản (ETag).
public sealed record DeleteNewsCommand(long StaffId, long ArticleId, uint Version) : IRequest;
