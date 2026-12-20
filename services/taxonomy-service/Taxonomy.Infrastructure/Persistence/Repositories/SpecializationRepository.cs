using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;
using Taxonomy.Application.Interfaces;
using Taxonomy.Infrastructure.Persistence.Context;

namespace Taxonomy.Infrastructure.Persistence.Repositories;

// Triển khai EF Core cho ISpecializationRepository quản lý truy vấn bảng Specializations
public class SpecializationRepository : ISpecializationRepository
{
    private readonly TaxonomyDbContext _context;

    public SpecializationRepository(TaxonomyDbContext context)
    {
        _context = context;
    }

    // Tìm chuyên ngành theo Id kèm thông tin ngành cha (Major)
    public async Task<Specialization?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Specializations
            .Include(s => s.Major)
            .FirstOrDefaultAsync(s => s.SpecializationId == id, cancellationToken);
    }

    // Lấy chi tiết chuyên ngành kèm ngành cha, các khung chương trình và danh sách môn học liên kết
    public async Task<Specialization?> GetByIdWithRelationsAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Specializations
            .AsNoTracking()
            .Include(s => s.Major)
            .Include(s => s.Curricula)
                .ThenInclude(c => c.CurriculumCourses)
            .FirstOrDefaultAsync(s => s.SpecializationId == id, cancellationToken);
    }

    // Tìm chuyên ngành theo MajorId và mã chuyên ngành (không phân biệt hoa thường)
    public async Task<Specialization?> GetByCodeAsync(long majorId, string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Specializations
            .Include(s => s.Major)
            .FirstOrDefaultAsync(s => s.MajorId == majorId && s.SpecializationCode.ToUpper() == normalizedCode, cancellationToken);
    }

    // Lấy danh sách chuyên ngành có phân trang, lọc theo ngành/trạng thái và tìm kiếm theo mã hoặc tên
    public async Task<(IEnumerable<Specialization> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        long? majorId,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Specializations
            .AsNoTracking()
            .Include(s => s.Major)
            .Include(s => s.Curricula)
            .AsQueryable();

        if (majorId.HasValue)
        {
            query = query.Where(s => s.MajorId == majorId.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(s => s.IsActive == isActive.Value);
        }

        // Tìm kiếm theo mã/tên chuyên ngành hoặc mã/tên ngành cha (ILike cho PostgreSQL)
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.SpecializationCode, pattern) ||
                EF.Functions.ILike(s.SpecializationName, pattern) ||
                (s.Major != null && (EF.Functions.ILike(s.Major.MajorCode, pattern) || EF.Functions.ILike(s.Major.MajorName, pattern))));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    // Kiểm tra mã chuyên ngành đã tồn tại trong cùng ngành học chưa (có thể loại trừ một Id khi sửa)
    public async Task<bool> ExistsCodeAsync(long majorId, string code, long? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Specializations
            .AnyAsync(s => s.MajorId == majorId &&
                           s.SpecializationCode.ToUpper() == normalizedCode &&
                           (!excludeId.HasValue || s.SpecializationId != excludeId.Value), cancellationToken);
    }

    // Kiểm tra chuyên ngành có đang liên kết với khung chương trình nào không (chặn xóa)
    public async Task<bool> HasLinkedCurriculaAsync(long specializationId, CancellationToken cancellationToken = default)
    {
        return await _context.Curricula
            .AnyAsync(c => c.SpecializationId == specializationId, cancellationToken);
    }

    // Thêm mới thực thể Specialization vào DbContext
    public async Task AddAsync(Specialization specialization, CancellationToken cancellationToken = default)
    {
        await _context.Specializations.AddAsync(specialization, cancellationToken);
    }

    // Đánh dấu cập nhật thực thể Specialization
    public void Update(Specialization specialization)
    {
        _context.Specializations.Update(specialization);
    }

    // Đánh dấu xóa thực thể Specialization
    public void Delete(Specialization specialization)
    {
        _context.Specializations.Remove(specialization);
    }

    // Lưu mọi thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
