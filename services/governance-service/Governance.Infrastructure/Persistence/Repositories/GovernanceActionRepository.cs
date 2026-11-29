using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;

namespace Governance.Infrastructure.Persistence.Repositories;

// Repository EF Core chỉ ghi (append-only) cho bảng GovernanceActions vì đây là lịch sử xử lý bất biến
public sealed class GovernanceActionRepository : IGovernanceActionRepository
{
    private readonly GovernanceDbContext _context;

    public GovernanceActionRepository(GovernanceDbContext context)
    {
        _context = context;
    }

    // Thêm mới bản ghi biện pháp xử lý quản trị
    public async Task AddAsync(GovernanceAction action, CancellationToken cancellationToken = default)
        => await _context.GovernanceActions.AddAsync(action, cancellationToken);

    // Lưu các thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await _context.SaveChangesAsync(cancellationToken);
}
