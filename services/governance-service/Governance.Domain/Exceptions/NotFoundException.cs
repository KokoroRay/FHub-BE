namespace Governance.Domain.Exceptions;

public class NotFoundException : GovernanceException
{
    public NotFoundException(string message) : base(message)
    {
    }
}
