namespace Governance.Domain.Exceptions;

// Ngoại lệ khi thao tác xung đột với trạng thái dữ liệu hiện tại (ánh xạ sang HTTP 409)
public class ConflictException : GovernanceException
{
    public ConflictException(string message)
        : base(message)
    {
    }
}
