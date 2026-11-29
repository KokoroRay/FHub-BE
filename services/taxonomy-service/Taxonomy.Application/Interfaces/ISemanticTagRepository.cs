using Taxonomy.Domain.Entities;

namespace Taxonomy.Application.Interfaces;

// Hợp đồng repository cho entity SemanticTag và các liên kết của nó
public interface ISemanticTagRepository
{
    // Lấy semantic tag theo ID
    Task<SemanticTag?> GetByIdAsync(long semanticTagId, CancellationToken cancellationToken = default);

    // Lấy semantic tag theo tên đã chuẩn hóa (slug)
    Task<SemanticTag?> GetByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default);

    // Kiểm tra tên chuẩn hóa đã tồn tại chưa (có thể loại trừ một tagId khi cập nhật)
    Task<bool> ExistsNormalizedNameAsync(string normalizedName, long? excludeTagId = null, CancellationToken cancellationToken = default);

    // Lấy danh sách semantic tag phân trang kèm bộ lọc, sắp xếp và số lần sử dụng
    Task<(IReadOnlyList<SemanticTag> Items, int TotalCount, Dictionary<long, int> UsageCounts)> GetPagedAsync(
        string? searchTerm,
        string? status,
        bool? isAiGenerated,
        string? sortBy,
        string? sortDir,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    // Đếm tổng số lần sử dụng của một semantic tag trên môn học và nội dung
    Task<(int TotalUsage, int CourseNodeUsage, int ContentUsage)> GetUsageCountsAsync(long semanticTagId, CancellationToken cancellationToken = default);

    // Thêm mới semantic tag
    Task<SemanticTag> AddAsync(SemanticTag tag, CancellationToken cancellationToken = default);

    // Cập nhật thông tin semantic tag
    Task UpdateAsync(SemanticTag tag, CancellationToken cancellationToken = default);

    // Lưu toàn bộ thay đổi xuống cơ sở dữ liệu
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    // Gộp nhiều semantic tag nguồn vào một semantic tag đích
    Task<Taxonomy.Application.DTOs.SemanticTags.MergeSemanticTagsResultDto> MergeTagsAsync(
        long destinationTagId,
        IReadOnlyList<long> sourceTagIds,
        long? performedByUserId,
        CancellationToken cancellationToken = default);
}
