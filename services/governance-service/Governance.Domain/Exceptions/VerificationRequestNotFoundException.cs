namespace Governance.Domain.Exceptions;

/// <summary>
/// Thrown when a ManualVerificationRequest is not found. Maps to HTTP 404.
/// </summary>
public sealed class VerificationRequestNotFoundException : NotFoundException
{
    public VerificationRequestNotFoundException(long id)
        : base($"ManualVerificationRequest with Id '{id}' was not found.")
    {
    }
}
