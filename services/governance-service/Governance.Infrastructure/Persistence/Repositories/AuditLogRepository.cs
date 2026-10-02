using Microsoft.EntityFrameworkCore;
using Governance.Domain.Entities;
using Governance.Domain.Interfaces;
using Governance.Infrastructure.Persistence.Context;

namespace Governance.Infrastructure.Persistence.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly GovernanceDbContext _context;

    public AuditLogRepository(GovernanceDbContext context)
    {
        _context = context;
    }

    public async Task<AuditLog?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .Include(a => a.ActorAccount)
            .FirstOrDefaultAsync(a => a.AuditLogId == id, cancellationToken);
    }

    public async Task<(IEnumerable<AuditLog> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        DateTime? fromDate,
        DateTime? toDate,
        string? actionType,
        string? entityType,
        long? actorAccountId,
        string? searchTerm,
        CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(fromDate, toDate, actionType, entityType, actorAccountId, searchTerm);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IEnumerable<AuditLog>> GetExportListAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? actionType,
        string? entityType,
        long? actorAccountId,
        string? searchTerm,
        int? maxRecords,
        CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(fromDate, toDate, actionType, entityType, actorAccountId, searchTerm);

        var limit = maxRecords.HasValue && maxRecords.Value > 0 ? maxRecords.Value : 1000;

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        await _context.AuditLogs.AddAsync(auditLog, cancellationToken);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<AuditLog> BuildQuery(
        DateTime? fromDate,
        DateTime? toDate,
        string? actionType,
        string? entityType,
        long? actorAccountId,
        string? searchTerm)
    {
        var query = _context.AuditLogs
            .Include(a => a.ActorAccount)
            .AsNoTracking();

        if (fromDate.HasValue)
        {
            query = query.Where(a => a.CreatedAt >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(a => a.CreatedAt <= toDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(actionType))
        {
            var action = actionType.Trim().ToUpper();
            query = query.Where(a => a.ActionType.ToUpper() == action);
        }

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            var entity = entityType.Trim().ToUpper();
            query = query.Where(a => a.EntityType.ToUpper() == entity);
        }

        if (actorAccountId.HasValue)
        {
            query = query.Where(a => a.ActorAccountId == actorAccountId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(a =>
                a.ActionType.ToLower().Contains(term) ||
                a.EntityType.ToLower().Contains(term) ||
                (a.OldValues != null && a.OldValues.ToLower().Contains(term)) ||
                (a.NewValues != null && a.NewValues.ToLower().Contains(term)) ||
                (a.IpAddress != null && a.IpAddress.ToLower().Contains(term)));
        }

        return query;
    }
}
