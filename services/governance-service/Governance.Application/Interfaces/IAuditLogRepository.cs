using Governance.Domain.Entities;

namespace Governance.Application.Interfaces;

// Bộ tiêu chí lọc và phân trang khi truy vấn nhật ký kiểm toán.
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

// Bộ tiêu chí lọc khi xuất tệp nhật ký kiểm toán.
public sealed record AuditLogExportParameters(
    string? ActionType = null,
    string? EntityType = null,
    long? ActorAccountId = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    int MaxRecords = 1000
);

// Giao diện repository thao tác với thực thể nhật ký kiểm toán AuditLog.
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
