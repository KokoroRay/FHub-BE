using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;
using Taxonomy.Application.Interfaces;
using Taxonomy.Infrastructure.Persistence.Context;

namespace Taxonomy.Infrastructure.Persistence.Repositories;

// Triển khai EF Core cho ICampusRepository quản lý truy vấn bảng Campuses
public class CampusRepository : ICampusRepository
{
    private readonly TaxonomyDbContext _context;

    public CampusRepository(TaxonomyDbContext context)
    {
        _context = context;
    }

    // Tìm cơ sở đào tạo theo Id
    public async Task<Campus?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Campuses
            .FirstOrDefaultAsync(c => c.CampusId == id, cancellationToken);
    }

    // Tìm cơ sở đào tạo theo mã CampusCode (không phân biệt hoa thường)
    public async Task<Campus?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Campuses
            .FirstOrDefaultAsync(c => c.CampusCode.ToUpper() == normalizedCode, cancellationToken);
    }

    // Lấy danh sách cơ sở đào tạo có phân trang, lọc trạng thái và tìm kiếm theo mã/tên/thành phố
    public async Task<(IEnumerable<Campus> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Campuses.AsNoTracking();

        // Lọc theo trạng thái hoạt động nếu có truyền
        if (isActive.HasValue)
        {
            query = query.Where(c => c.IsActive == isActive.Value);
        }

        // Lọc từ khóa theo mã cơ sở, tên cơ sở hoặc thành phố
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(c =>
                c.CampusCode.ToLower().Contains(term) ||
                c.CampusName.ToLower().Contains(term) ||
                c.City.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    // Kiểm tra mã cơ sở đã tồn tại chưa (có thể loại trừ một Id khi cập nhật)
    public async Task<bool> ExistsCodeAsync(string code, long? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Campuses
            .AnyAsync(c => c.CampusCode.ToUpper() == normalizedCode &&
                           (!excludeId.HasValue || c.CampusId != excludeId.Value), cancellationToken);
    }

    // Kiểm tra cơ sở đào tạo còn liên kết với ngành học nào không (chặn xóa)
    public async Task<bool> HasLinkedAssociationsAsync(long campusId, CancellationToken cancellationToken = default)
    {
        return await _context.CampusMajors
            .AnyAsync(cm => cm.CampusId == campusId, cancellationToken);
    }

    // Thêm mới thực thể Campus vào DbContext
    public async Task AddAsync(Campus campus, CancellationToken cancellationToken = default)
    {
        await _context.Campuses.AddAsync(campus, cancellationToken);
    }

    // Đánh dấu cập nhật thực thể Campus
    public void Update(Campus campus)
    {
        _context.Campuses.Update(campus);
    }

    // Đánh dấu xóa thực thể Campus
    public void Delete(Campus campus)
    {
        _context.Campuses.Remove(campus);
    }

    // Lưu mọi thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
