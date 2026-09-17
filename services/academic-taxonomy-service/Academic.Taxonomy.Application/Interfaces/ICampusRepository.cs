using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Academic.Taxonomy.Domain.Entities;

namespace Academic.Taxonomy.Application.Interfaces;

/// <summary>
/// Interface định nghĩa các thao tác dữ liệu cho Campus.
/// Được triển khai bởi CampusRepository trong tầng Infrastructure.
/// </summary>
public interface ICampusRepository
{
    /// <summary>Lấy Campus theo ID. Trả về null nếu không tìm thấy.</summary>
    Task<Campus?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Lấy danh sách tất cả Campus, hỗ trợ lọc theo từ khóa (tìm theo tên).</summary>
    Task<IEnumerable<Campus>> GetAllAsync(string? searchTerm = null, CancellationToken cancellationToken = default);

    /// <summary>Lấy Campus theo tên (dùng để kiểm tra trùng tên). Trả về null nếu không có.</summary>
    Task<Campus?> GetByNameAsync(string campusName, CancellationToken cancellationToken = default);

    /// <summary>Lấy Campus theo mã (CampusCode). Dùng để kiểm tra trùng mã. Trả về null nếu không có.</summary>
    Task<Campus?> GetByCodeAsync(string campusCode, CancellationToken cancellationToken = default);

    /// <summary>Thêm Campus mới vào Database.</summary>
    Task AddAsync(Campus campus, CancellationToken cancellationToken = default);

    /// <summary>Cập nhật thông tin Campus đã có trong Database.</summary>
    Task UpdateAsync(Campus campus, CancellationToken cancellationToken = default);

    /// <summary>Xóa Campus khỏi Database.</summary>
    Task DeleteAsync(Campus campus, CancellationToken cancellationToken = default);

    /// <summary>Kiểm tra Campus với ID đã cho có tồn tại không.</summary>
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Kiểm tra Campus có đang được tham chiếu bởi CampusMajors (quan hệ) không.</summary>
    Task<bool> IsInUseAsync(int campusId, CancellationToken cancellationToken = default);
}
