namespace Governance.Domain.Exceptions;

// Ngoại lệ khi không tìm thấy tài nguyên được yêu cầu (ánh xạ sang HTTP 404)
public class NotFoundException : GovernanceException
{
    public NotFoundException(string name, object key)
        : base($"Entity \"{name}\" ({key}) was not found.")
    {
    }

    public NotFoundException(string message)
        : base(message)
    {
    }
}
