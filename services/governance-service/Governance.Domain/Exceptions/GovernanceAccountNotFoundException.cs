namespace Governance.Domain.Exceptions;

// Ngoại lệ khi không tìm thấy tài khoản quản trị GovernanceAccount (ánh xạ sang HTTP 404)
public sealed class GovernanceAccountNotFoundException : NotFoundException
{
    public GovernanceAccountNotFoundException(long id)
        : base($"GovernanceAccount with Id '{id}' was not found.")
    {
    }
}
