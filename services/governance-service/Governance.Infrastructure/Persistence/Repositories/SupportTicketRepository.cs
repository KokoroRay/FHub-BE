using Governance.Application.Interfaces;
using Governance.Domain.Constants;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Governance.Infrastructure.Persistence.Repositories;

// Repository EF Core quản lý phiếu hỗ trợ (SupportTicket) và tin nhắn trao đổi (SupportTicketMessage)
public class SupportTicketRepository : ISupportTicketRepository
{
    private readonly GovernanceDbContext _dbContext;

    public SupportTicketRepository(GovernanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Lấy phiếu hỗ trợ theo ID
    public async Task<SupportTicket?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .FirstOrDefaultAsync(x => x.SupportTicketId == id, cancellationToken);
    }

    // Lấy chi tiết phiếu hỗ trợ kèm người xử lý và toàn bộ tin nhắn (bao gồm ghi chú nội bộ) sắp xếp theo thời gian gửi
    public async Task<SupportTicket?> GetByIdWithDetailsAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .Include(x => x.HandlerAccount)
            .Include(x => x.Messages.OrderBy(m => m.SentAt))
            .FirstOrDefaultAsync(x => x.SupportTicketId == id, cancellationToken);
    }

    // Quá tải lấy danh sách phiếu hỗ trợ có phân trang không kèm từ khóa tìm kiếm
    public Task<(IReadOnlyList<SupportTicket> Items, int TotalCount)> GetPagedAsync(
        string? status,
        string? priority,
        string? category,
        long? submitterAccountId,
        long? handlerAccountId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return GetPagedAsync(status, priority, category, submitterAccountId, handlerAccountId, pageNumber, pageSize, null, cancellationToken);
    }

    // Lấy danh sách phiếu hỗ trợ có phân trang và lọc đa điều kiện (trạng thái, ưu tiên, danh mục, từ khóa, người gửi/xử lý)
    public async Task<(IReadOnlyList<SupportTicket> Items, int TotalCount)> GetPagedAsync(
        string? status,
        string? priority,
        string? category,
        long? submitterAccountId,
        long? handlerAccountId,
        int pageNumber,
        int pageSize,
        string? searchTerm,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.SupportTickets.AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToUpper();
            query = query.Where(x => x.Status.ToUpper() == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(priority))
        {
            var normalizedPriority = priority.Trim().ToUpper();
            query = query.Where(x => x.Priority.ToUpper() == normalizedPriority);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var normalizedCategory = category.Trim().ToUpper();
            query = query.Where(x => x.Category.ToUpper() == normalizedCategory);
        }

        // Tìm kiếm không phân biệt hoa thường theo mã phiếu hoặc tiêu đề bằng PostgreSQL ILike
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var trimmedSearch = searchTerm.Trim();
            query = query.Where(x => EF.Functions.ILike(x.TicketNumber, $"%{trimmedSearch}%") ||
                                     EF.Functions.ILike(x.Subject, $"%{trimmedSearch}%"));
        }

        if (submitterAccountId.HasValue)
        {
            query = query.Where(x => x.SubmitterUserId == submitterAccountId.Value);
        }

        if (handlerAccountId.HasValue)
        {
            query = query.Where(x => x.HandlerGovernanceAccountId == handlerAccountId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(x => x.HandlerAccount)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    // Kiểm tra người gửi có gửi trùng nội dung phản hồi trong khoảng thời gian chống spam gần đây hay không
    public async Task<bool> HasDuplicateRecentReplyAsync(
        long ticketId,
        long senderAccountId,
        string body,
        TimeSpan window,
        CancellationToken cancellationToken = default)
    {
        var threshold = DateTime.UtcNow.Subtract(window);
        var trimmedBody = body.Trim();

        return await _dbContext.SupportTicketMessages
            .AnyAsync(m => m.SupportTicketId == ticketId &&
                           m.SenderId == senderAccountId &&
                           m.SentAt >= threshold &&
                           m.Body.Trim() == trimmedBody &&
                           m.DeletedAt == null,
                      cancellationToken);
    }

    // Đếm số phiếu hỗ trợ đang mở của một sinh viên để kiểm soát giới hạn tối đa
    public async Task<int> CountActiveBySubmitterIdAsync(long submitterUserId, CancellationToken cancellationToken = default)
    {
        var activeStatuses = SupportTicketConstants.Statuses.Active;
        return await _dbContext.SupportTickets
            .CountAsync(x => x.SubmitterUserId == submitterUserId && activeStatuses.Contains(x.Status), cancellationToken);
    }

    // Lấy thời điểm tạo phiếu gần nhất của sinh viên để áp dụng thời gian chờ (cooldown)
    public async Task<DateTime?> GetLatestTicketCreationTimeAsync(long submitterUserId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .Where(x => x.SubmitterUserId == submitterUserId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => (DateTime?)x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Kiểm tra mã phiếu (TicketNumber) đã tồn tại chưa để tránh trùng lặp khi sinh mã
    public async Task<bool> ExistsByTicketNumberAsync(string ticketNumber, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .AnyAsync(x => x.TicketNumber == ticketNumber, cancellationToken);
    }

    // Lấy chi tiết phiếu hỗ trợ dành cho sinh viên (chỉ lọc tin nhắn công khai, ẩn ghi chú nội bộ và tin đã xóa)
    public async Task<SupportTicket?> GetByIdWithDetailsForStudentAsync(long id, long studentUserId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .Include(x => x.HandlerAccount)
            .Include(x => x.Messages
                .Where(m => !m.IsInternalNote && m.DeletedAt == null)
                .OrderBy(m => m.SentAt))
            .FirstOrDefaultAsync(x => x.SupportTicketId == id && x.SubmitterUserId == studentUserId, cancellationToken);
    }

    // Thêm mới phiếu hỗ trợ
    public async Task AddAsync(SupportTicket ticket, CancellationToken cancellationToken = default)
    {
        await _dbContext.SupportTickets.AddAsync(ticket, cancellationToken);
    }

    // Thêm mới tin nhắn vào phiếu hỗ trợ
    public async Task AddMessageAsync(SupportTicketMessage message, CancellationToken cancellationToken = default)
    {
        await _dbContext.SupportTicketMessages.AddAsync(message, cancellationToken);
    }

    // Lưu các thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
