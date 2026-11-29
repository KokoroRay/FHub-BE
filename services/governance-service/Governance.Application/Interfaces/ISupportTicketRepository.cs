using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

// Giao diện repository quản lý phiếu hỗ trợ SupportTicket và tin nhắn trao đổi.
public interface ISupportTicketRepository
{
    Task<SupportTicket?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<SupportTicket?> GetByIdWithDetailsAsync(long id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<SupportTicket> Items, int TotalCount)> GetPagedAsync(
        string? status,
        string? priority,
        string? category,
        long? submitterAccountId,
        long? handlerAccountId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<SupportTicket> Items, int TotalCount)> GetPagedAsync(
        string? status,
        string? priority,
        string? category,
        long? submitterAccountId,
        long? handlerAccountId,
        int pageNumber,
        int pageSize,
        string? searchTerm,
        CancellationToken cancellationToken = default);
    Task<bool> HasDuplicateRecentReplyAsync(
        long ticketId,
        long senderAccountId,
        string body,
        TimeSpan window,
        CancellationToken cancellationToken = default);
    Task<int> CountActiveBySubmitterIdAsync(long submitterUserId, CancellationToken cancellationToken = default);
    Task<DateTime?> GetLatestTicketCreationTimeAsync(long submitterUserId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByTicketNumberAsync(string ticketNumber, CancellationToken cancellationToken = default);
    Task<SupportTicket?> GetByIdWithDetailsForStudentAsync(long id, long studentUserId, CancellationToken cancellationToken = default);
    Task AddAsync(SupportTicket ticket, CancellationToken cancellationToken = default);
    Task AddMessageAsync(SupportTicketMessage message, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
