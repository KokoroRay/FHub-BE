using Content.Application.DTOs.Articles;
using MediatR;

namespace Content.Application.Features.Queries.News;

// Truy vấn chi tiết một tin tức theo ID (hỗ trợ ẩn danh hoặc tác giả xem bản nháp).
public sealed record GetNewsItemQuery(long? StaffId, long ArticleId) : IRequest<ArticleDto>;
// Truy vấn danh sách tin tức có phân trang và lọc theo từ khóa, thẻ hoặc trạng thái.
public sealed record GetNewsListQuery(long? StaffId, string? Search = null,
    long? SemanticTagId = null, bool Mine = false, string? Status = null,
    int PageNumber = 1, int PageSize = 20) : IRequest<ArticlePage>;
