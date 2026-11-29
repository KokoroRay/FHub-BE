namespace Governance.Domain.Exceptions;

// Ngoại lệ khi không tìm thấy bản ghi AuditLog theo ID (ánh xạ sang HTTP 404)
public sealed class AuditLogNotFoundException : NotFoundException
{
    public AuditLogNotFoundException(long auditLogId)
        : base("AuditLog", auditLogId)
    {
    }
}
