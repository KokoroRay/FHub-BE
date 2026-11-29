namespace Governance.Domain.Exceptions;

// Ngoại lệ khi không tìm thấy yêu cầu xác minh thủ công theo ID (ánh xạ sang HTTP 404)
public sealed class VerificationRequestNotFoundException : NotFoundException
{
    public VerificationRequestNotFoundException(long id)
        : base($"ManualVerificationRequest with Id '{id}' was not found.")
    {
    }
}
