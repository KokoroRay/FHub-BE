using Governance.Application.Interfaces;
using Governance.Domain.Entities;
using Governance.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Governance.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of IAuditLogRepository.
/// </summary>
public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly GovernanceDbContext _context;

    public AuditLogRepository(GovernanceDbContext context)
    {
        _context = context;
    }

    public async Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetPagedAsync(
        AuditLogFilterParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs
            .AsNoTracking()
            .Include(a => a.ActorAccount)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.ActionType))
        {
            var actionType = parameters.ActionType.Trim().ToUpperInvariant();
            query = query.Where(a => a.ActionType.ToUpper() == actionType);
        }

        if (!string.IsNullOrWhiteSpace(parameters.EntityType))
        {
            var entityType = parameters.EntityType.Trim().ToUpperInvariant();
            query = query.Where(a => a.EntityType.ToUpper() == entityType);
        }

        if (parameters.ActorAccountId.HasValue)
        {
            query = query.Where(a => a.GovernanceAccountId == parameters.ActorAccountId.Value);
        }

        if (parameters.FromUtc.HasValue)
        {
            query = query.Where(a => a.CreatedAt >= parameters.FromUtc.Value);
        }

        if (parameters.ToUtc.HasValue)
        {
            query = query.Where(a => a.CreatedAt <= parameters.ToUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.SearchTerm))
        {
            var term = parameters.SearchTerm.Trim().ToLower();
            query = query.Where(a =>
                a.ActionType.ToLower().Contains(term) ||
                a.EntityType.ToLower().Contains(term) ||
                (a.IpAddress != null && a.IpAddress.ToLower().Contains(term)) ||
                (a.NewValues != null && a.NewValues.ToLower().Contains(term)) ||
                (a.OldValues != null && a.OldValues.ToLower().Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((parameters.PageNumber - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<AuditLog?> GetByIdWithActorAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        return await _context.AuditLogs
            .AsNoTracking()
            .Include(a => a.ActorAccount)
            .FirstOrDefaultAsync(a => a.AuditLogId == id, cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLog>> GetForExportAsync(
        AuditLogExportParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs
            .AsNoTracking()
            .Include(a => a.ActorAccount)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.ActionType))
        {
            var actionType = parameters.ActionType.Trim().ToUpperInvariant();
            query = query.Where(a => a.ActionType.ToUpper() == actionType);
        }

        if (!string.IsNullOrWhiteSpace(parameters.EntityType))
        {
            var entityType = parameters.EntityType.Trim().ToUpperInvariant();
            query = query.Where(a => a.EntityType.ToUpper() == entityType);
        }

        if (parameters.ActorAccountId.HasValue)
        {
            query = query.Where(a => a.GovernanceAccountId == parameters.ActorAccountId.Value);
        }

        if (parameters.FromUtc.HasValue)
        {
            query = query.Where(a => a.CreatedAt >= parameters.FromUtc.Value);
        }

        if (parameters.ToUtc.HasValue)
        {
            query = query.Where(a => a.CreatedAt <= parameters.ToUtc.Value);
        }

        var maxRecords = Math.Clamp(parameters.MaxRecords, 1, 10000);

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(maxRecords)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        AuditLog auditLog,
        CancellationToken cancellationToken = default)
    {
        await _context.AuditLogs.AddAsync(auditLog, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
