using Content.Application.DTOs.Series;
using MediatR;

namespace Content.Application.Features.Commands.Series;

// Lệnh tạo mới chuỗi bài viết ở trạng thái nháp (DRAFT).
public record CreateSeriesCommand(
    long UserId,
    CreateSeriesRequest Request) : IRequest<SeriesDetailDto>;

// Lệnh cập nhật thông tin chuỗi bài viết (tiêu đề, mô tả, ảnh bìa, trạng thái).
public record UpdateSeriesCommand(
    long UserId,
    long SeriesId,
    UpdateSeriesRequest Request) : IRequest<SeriesDetailDto>;

// Lệnh thêm một mục nội dung (Article, Workflow hoặc Question) vào chuỗi bài viết.
public record AddSeriesItemCommand(
    long UserId,
    long SeriesId,
    AddSeriesItemRequest Request) : IRequest<SeriesDetailDto>;

// Lệnh xóa một mục nội dung khỏi chuỗi bài viết.
public record RemoveSeriesItemCommand(
    long UserId,
    long SeriesId,
    long SeriesItemId) : IRequest;

// Lệnh sắp xếp lại thứ tự toàn bộ các mục trong chuỗi bài viết.
public record ReorderSeriesItemsCommand(
    long UserId,
    long SeriesId,
    ReorderSeriesItemsRequest Request) : IRequest<SeriesDetailDto>;

// Lệnh xóa mềm chuỗi bài viết.
public record DeleteSeriesCommand(
    long UserId,
    long SeriesId) : IRequest;
