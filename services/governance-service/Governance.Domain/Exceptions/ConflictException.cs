namespace Governance.Domain.Exceptions;

public class ConflictException : GovernanceException
{
    public ConflictException(string message) : base(message)
    {
    }
}
