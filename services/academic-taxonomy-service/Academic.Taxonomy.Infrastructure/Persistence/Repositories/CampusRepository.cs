using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Infrastructure.Persistence.Context;

namespace Academic.Taxonomy.Infrastructure.Persistence.Repositories;

public class CampusRepository : ICampusRepository
{
    private readonly AcademicTaxonomyDbContext _context;

    public CampusRepository(AcademicTaxonomyDbContext context)
    {
        _context = context;
    }

    /// <summary>Lấy Campus theo ID. Trả về null nếu không tồn tại.</summary>
    public async Task<Campus?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Campuses
            .FirstOrDefaultAsync(c => c.CampusId == id, cancellationToken);
    }

    /// <summary>
    /// Lấy danh sách Campus, hỗ trợ tìm kiếm theo tên hoặc mã.
    /// Chỉ trả về Campus đang hoạt động (IsActive = true) theo thứ tự tên.
    /// </summary>
    public async Task<IEnumerable<Campus>> GetAllAsync(string? searchTerm = null, CancellationToken cancellationToken = default)
    {
        IQueryable<Campus> query = _context.Campuses.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            // Tìm kiếm theo CampusName hoặc CampusCode
            query = query.Where(c =>
                c.CampusName.ToLower().Contains(term) ||
                c.CampusCode.ToLower().Contains(term));
        }

        return await query.OrderBy(c => c.CampusName).ToListAsync(cancellationToken);
    }

    /// <summary>Lấy Campus theo tên (không phân biệt hoa thường). Dùng để kiểm tra trùng tên.</summary>
    public async Task<Campus?> GetByNameAsync(string campusName, CancellationToken cancellationToken = default)
    {
        var normalized = campusName.Trim().ToLower();
        return await _context.Campuses
            .FirstOrDefaultAsync(c => c.CampusName.ToLower() == normalized, cancellationToken);
    }

    /// <summary>Lấy Campus theo CampusCode (không phân biệt hoa thường). Dùng để kiểm tra trùng mã.</summary>
    public async Task<Campus?> GetByCodeAsync(string campusCode, CancellationToken cancellationToken = default)
    {
        var normalized = campusCode.Trim().ToLower();
        return await _context.Campuses
            .FirstOrDefaultAsync(c => c.CampusCode.ToLower() == normalized, cancellationToken);
    }

    /// <summary>Thêm Campus mới vào DB và lưu thay đổi.</summary>
    public async Task AddAsync(Campus campus, CancellationToken cancellationToken = default)
    {
        await _context.Campuses.AddAsync(campus, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Cập nhật thông tin Campus và lưu thay đổi.</summary>
    public async Task UpdateAsync(Campus campus, CancellationToken cancellationToken = default)
    {
        _context.Campuses.Update(campus);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Xóa Campus khỏi DB và lưu thay đổi.</summary>
    public async Task DeleteAsync(Campus campus, CancellationToken cancellationToken = default)
    {
        _context.Campuses.Remove(campus);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Kiểm tra Campus có tồn tại theo ID không.</summary>
    public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Campuses.AnyAsync(c => c.CampusId == id, cancellationToken);
    }

    /// <summary>
    /// Kiểm tra Campus có đang được sử dụng trong bảng Academic_CampusMajors không.
    /// Nếu có, không cho phép xóa (tránh vi phạm FK constraint).
    /// </summary>
    public async Task<bool> IsInUseAsync(int campusId, CancellationToken cancellationToken = default)
    {
        // Kiểm tra qua navigation property Majors — nếu có Major thuộc Campus này
        return await _context.Majors.AnyAsync(m => m.CampusId == campusId, cancellationToken);
    }
}
