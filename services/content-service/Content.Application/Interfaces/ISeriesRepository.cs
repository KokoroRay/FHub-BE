using Content.Application.DTOs.Series;
using Content.Application.Features.Queries.Series;
using Content.Domain.Entities;

namespace Content.Application.Interfaces;

// Giao diện kho lưu trữ cho chuỗi bài viết (Series) và các mục nội dung bên trong.
public interface ISeriesRepository
{
    // Đọc dữ liệu
    // Tìm chuỗi bài viết chưa bị xóa mềm theo ID (kèm danh sách các mục).
    Task<Series?> FindAsync(long seriesId, CancellationToken ct);

    // Ghi dữ liệu
    // Đưa chuỗi bài viết mới vào trạng thái chờ lưu.
    void Add(Series series);

    // Lưu toàn bộ thay đổi của chuỗi bài viết (siêu dữ liệu và các mục) một cách nguyên tử.
    Task SaveAsync(Series series, CancellationToken ct);

    // Thêm một mục nội dung vào chuỗi bài viết và lưu ngay.
    Task AddItemAsync(SeriesItem item, CancellationToken ct);

    // Xóa một mục nội dung theo ID và lưu ngay.
    Task RemoveItemAsync(long seriesItemId, CancellationToken ct);

    // Cập nhật lại thứ tự vị trí cho toàn bộ các mục trong chuỗi bài viết.
    Task ReorderItemsAsync(long seriesId, IReadOnlyList<(long SeriesItemId, int NewPosition)> positions, CancellationToken ct);

    // Danh sách
    // Lấy danh sách chuỗi bài viết có phân trang và bộ lọc.
    Task<SeriesPage> ListAsync(GetSeriesListQuery request, CancellationToken ct);
}
