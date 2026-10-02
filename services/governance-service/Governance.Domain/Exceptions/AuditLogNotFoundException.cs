namespace Governance.Domain.Exceptions;

/// <summary>
/// Thrown when an AuditLog record is not found. Maps to HTTP 404.
/// </summary>
public sealed class AuditLogNotFoundException : NotFoundException
{
    public AuditLogNotFoundException(long auditLogId)
        : base("AuditLog", auditLogId)
    {
    }
}
