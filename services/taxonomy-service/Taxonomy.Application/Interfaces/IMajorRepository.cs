using Taxonomy.Domain.Entities;

namespace Taxonomy.Application.Interfaces;

// Giao diện kho lưu trữ quản lý truy xuất, cập nhật ngành học (Major) và khung chương trình liên quan
public interface IMajorRepository
{
    Task<Major?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Major?> GetByIdWithRelationsAsync(long id, CancellationToken cancellationToken = default);
    Task<Major?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<Major?> GetByCodeWithRelationsAsync(string code, CancellationToken cancellationToken = default);
    Task<(IEnumerable<Major> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        bool? isActive,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsCodeAsync(string code, long? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> HasLinkedAssociationsAsync(long majorId, CancellationToken cancellationToken = default);
    Task AddAsync(Major major, CancellationToken cancellationToken = default);
    void Update(Major major);
    void Delete(Major major);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    // Thêm hoặc gắn môn học vào một học kỳ cụ thể trong khung chương trình của ngành
    Task AddCourseToCurriculumAsync(
        long majorId,
        short semesterNumber,
        string courseCode,
        string courseTitle,
        short credits,
        List<string>? prerequisites,
        bool isMandatory,
        CancellationToken cancellationToken = default);

    // Gỡ môn học khỏi một học kỳ trong khung chương trình của ngành
    Task<bool> RemoveCourseFromCurriculumAsync(
        long majorId,
        short semesterNumber,
        string courseCode,
        CancellationToken cancellationToken = default);
}
