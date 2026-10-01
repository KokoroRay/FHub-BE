using Governance.Application.Interfaces;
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
            .Include(x => x.SubmitterAccount)
            .Include(x => x.HandlerAccount)
            .Include(x => x.Messages).ThenInclude(m => m.SenderAccount)
            .FirstOrDefaultAsync(x => x.SupportTicketId == id, cancellationToken);
    }

    public async Task<(IReadOnlyList<SupportTicket> Items, int TotalCount)> GetPagedAsync(
        string? status,
        string? priority,
        string? category,
        long? submitterAccountId,
        long? handlerAccountId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.SupportTickets.AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(x => x.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(priority))
        {
            query = query.Where(x => x.Priority == priority);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(x => x.Category == category);
        }

        if (submitterAccountId.HasValue)
        {
            query = query.Where(x => x.SubmitterAccountId == submitterAccountId.Value);
        }

        if (handlerAccountId.HasValue)
        {
            query = query.Where(x => x.HandlerAccountId == handlerAccountId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(x => x.SubmitterAccount)
            .Include(x => x.HandlerAccount)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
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
