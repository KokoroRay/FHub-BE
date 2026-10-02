using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

/// <summary>
/// Filter criteria for querying audit logs with pagination.
/// </summary>
public sealed record AuditLogFilterParameters(
    string? ActionType = null,
    string? EntityType = null,
    long? ActorAccountId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20
);

/// <summary>
/// Filter criteria for exporting audit logs.
/// </summary>
public sealed record AuditLogExportParameters(
    string? ActionType = null,
    string? EntityType = null,
    long? ActorAccountId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    int MaxRecords = 1000
);

/// <summary>
/// Repository interface for AuditLog entity operations.
/// </summary>
public interface IAuditLogRepository
{
    Task<(IReadOnlyList<AuditLog> Items, int TotalCount)> GetPagedAsync(
        AuditLogFilterParameters parameters,
        CancellationToken cancellationToken = default);

    Task<AuditLog?> GetByIdWithActorAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLog>> GetForExportAsync(
        AuditLogExportParameters parameters,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        AuditLog auditLog,
        CancellationToken cancellationToken = default);
}
