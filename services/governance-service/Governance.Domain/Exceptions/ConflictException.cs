namespace Governance.Domain.Exceptions;

/// <summary>
/// Thrown when an operation would conflict with current state. Maps to HTTP 409.
/// </summary>
public class ConflictException : GovernanceException
{
    public ConflictException(string message)
        : base(message)
    {
    }
}
