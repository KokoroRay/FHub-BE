using Content.Application.DTOs.Series;
using MediatR;

namespace Content.Application.Features.Queries.Series;

// Truy vấn danh sách chuỗi bài viết có phân trang và bộ lọc.
public record GetSeriesListQuery(
    long UserId,
    bool Mine = false,
    string? Search = null,
    int PageNumber = 1,
    int PageSize = 20,
    string? SortBy = null) : IRequest<SeriesPage>;

// Truy vấn chi tiết chuỗi bài viết bao gồm toàn bộ các mục bên trong.
public record GetSeriesDetailQuery(
    long UserId,
    long SeriesId) : IRequest<SeriesDetailDto>;
