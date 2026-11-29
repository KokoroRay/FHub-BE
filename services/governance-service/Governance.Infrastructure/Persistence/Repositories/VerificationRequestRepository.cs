using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Governance.Infrastructure.Persistence.Repositories;

// Repository EF Core quản lý các yêu cầu xác minh tài khoản thủ công (ManualVerificationRequest)
public sealed class VerificationRequestRepository : IVerificationRequestRepository
{
    private readonly GovernanceDbContext _context;

    public VerificationRequestRepository(GovernanceDbContext context)
    {
        _context = context;
    }

    // Lấy yêu cầu xác minh theo ID
    public async Task<ManualVerificationRequest?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => await _context.ManualVerificationRequests
            .FirstOrDefaultAsync(r => r.ManualVerificationRequestId == id, cancellationToken);

    // Tìm yêu cầu xác minh đang chờ duyệt (PENDING) của một người dùng
    public async Task<ManualVerificationRequest?> GetPendingByAccountIdAsync(
        long requesterAccountId,
        CancellationToken cancellationToken = default)
        => await _context.ManualVerificationRequests
            .FirstOrDefaultAsync(r =>
                r.RequesterUserId == requesterAccountId
                && r.Status == "PENDING", cancellationToken);

    // Lấy yêu cầu xác minh mới nhất của một người dùng
    public async Task<ManualVerificationRequest?> GetLatestByUserIdAsync(
        long userId,
        CancellationToken cancellationToken = default)
        => await _context.ManualVerificationRequests
            .OrderByDescending(r => r.SubmittedAt)
            .FirstOrDefaultAsync(r => r.RequesterUserId == userId, cancellationToken);

    // Lấy danh sách yêu cầu xác minh có lọc theo trạng thái và phân trang
    public async Task<IReadOnlyList<ManualVerificationRequest>> GetListAsync(
        string? status,
        int pageNumber = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ManualVerificationRequests.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => r.Status == status.ToUpper());
        }

        return await query
            .OrderByDescending(r => r.SubmittedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    // Thêm mới yêu cầu xác minh
    public async Task AddAsync(ManualVerificationRequest request, CancellationToken cancellationToken = default)
        => await _context.ManualVerificationRequests.AddAsync(request, cancellationToken);

    // Lưu các thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);
}
