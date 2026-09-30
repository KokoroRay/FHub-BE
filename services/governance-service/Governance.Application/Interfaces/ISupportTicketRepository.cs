using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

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
    Task AddAsync(SupportTicket ticket, CancellationToken cancellationToken = default);
    Task AddMessageAsync(SupportTicketMessage message, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
