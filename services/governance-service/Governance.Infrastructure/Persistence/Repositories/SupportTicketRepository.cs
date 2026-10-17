using Governance.Application.Interfaces;
using Governance.Domain.Constants;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Governance.Infrastructure.Persistence.Repositories;

public class SupportTicketRepository : ISupportTicketRepository
{
    private readonly GovernanceDbContext _dbContext;

    public SupportTicketRepository(GovernanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SupportTicket?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .FirstOrDefaultAsync(x => x.SupportTicketId == id, cancellationToken);
    }

    public async Task<SupportTicket?> GetByIdWithDetailsAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .Include(x => x.HandlerAccount)
            .Include(x => x.Messages.OrderBy(m => m.SentAt))
            .FirstOrDefaultAsync(x => x.SupportTicketId == id, cancellationToken);
    }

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

    public async Task<int> CountActiveBySubmitterIdAsync(long submitterUserId, CancellationToken cancellationToken = default)
    {
        var activeStatuses = SupportTicketConstants.Statuses.Active;
        return await _dbContext.SupportTickets
            .CountAsync(x => x.SubmitterUserId == submitterUserId && activeStatuses.Contains(x.Status), cancellationToken);
    }

    public async Task<DateTime?> GetLatestTicketCreationTimeAsync(long submitterUserId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .Where(x => x.SubmitterUserId == submitterUserId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => (DateTime?)x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ExistsByTicketNumberAsync(string ticketNumber, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .AnyAsync(x => x.TicketNumber == ticketNumber, cancellationToken);
    }

    public async Task<SupportTicket?> GetByIdWithDetailsForStudentAsync(long id, long studentUserId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .Include(x => x.HandlerAccount)
            .Include(x => x.Messages
                .Where(m => !m.IsInternalNote && m.DeletedAt == null)
                .OrderBy(m => m.SentAt))
            .FirstOrDefaultAsync(x => x.SupportTicketId == id && x.SubmitterUserId == studentUserId, cancellationToken);
    }

    public async Task AddAsync(SupportTicket ticket, CancellationToken cancellationToken = default)
    {
        await _dbContext.SupportTickets.AddAsync(ticket, cancellationToken);
    }

    public async Task AddMessageAsync(SupportTicketMessage message, CancellationToken cancellationToken = default)
    {
        await _dbContext.SupportTicketMessages.AddAsync(message, cancellationToken);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
