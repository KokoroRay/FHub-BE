using Governance.Domain.Entities;

namespace Governance.Domain.Interfaces;

public interface IAuditLogRepository
{
    Task<AuditLog?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<(IEnumerable<AuditLog> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        DateTime? fromDate,
        DateTime? toDate,
        string? actionType,
        string? entityType,
        long? actorAccountId,
        string? searchTerm,
        CancellationToken cancellationToken = default);
    Task<IEnumerable<AuditLog>> GetExportListAsync(
        DateTime? fromDate,
        DateTime? toDate,
        string? actionType,
        string? entityType,
        long? actorAccountId,
        string? searchTerm,
        int? maxRecords,
        CancellationToken cancellationToken = default);
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
