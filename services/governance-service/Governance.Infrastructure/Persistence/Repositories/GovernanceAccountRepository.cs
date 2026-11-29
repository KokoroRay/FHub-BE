using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Governance.Infrastructure.Persistence.Repositories;

// Repository EF Core truy vấn và quản lý tài khoản nhân sự quản trị (GovernanceAccount)
public sealed class GovernanceAccountRepository : IGovernanceAccountRepository
{
    private readonly GovernanceDbContext _context;

    public GovernanceAccountRepository(GovernanceDbContext context)
    {
        _context = context;
    }

    // Tìm tài khoản quản trị theo GovernanceAccountId
    public async Task<GovernanceAccount?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => await _context.GovernanceAccounts
            .FirstOrDefaultAsync(a => a.GovernanceAccountId == id, cancellationToken);

    // Tìm tài khoản quản trị theo StaffId từ Identity Service
    public async Task<GovernanceAccount?> GetByStaffIdAsync(long staffId, CancellationToken cancellationToken = default)
        => await _context.GovernanceAccounts
            .FirstOrDefaultAsync(a => a.StaffId == staffId, cancellationToken);

    // Lấy chi tiết tài khoản quản trị kèm lịch sử hành động và yêu cầu xác minh đã duyệt
    public async Task<GovernanceAccount?> GetByIdWithDetailsAsync(long id, CancellationToken cancellationToken = default)
        => await _context.GovernanceAccounts
            .Include(a => a.PerformedGovernanceActions
                .OrderByDescending(ga => ga.CreatedAt))
            .Include(a => a.ReviewedVerificationRequests
                .OrderByDescending(vr => vr.SubmittedAt))
            .FirstOrDefaultAsync(a => a.GovernanceAccountId == id, cancellationToken);

    // Lấy danh sách tài khoản quản trị có phân trang và lọc theo trạng thái hoạt động
    public async Task<(IReadOnlyList<GovernanceAccount> Items, int TotalCount)> GetPagedAsync(
        string? governanceRole,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.GovernanceAccounts.AsNoTracking();

        if (isActive.HasValue)
            query = query.Where(a => a.IsActive == isActive.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    // Thêm mới tài khoản quản trị
    public async Task AddAsync(GovernanceAccount account, CancellationToken cancellationToken = default)
        => await _context.GovernanceAccounts.AddAsync(account, cancellationToken);

    // Lưu các thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);
}
