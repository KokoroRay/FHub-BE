namespace Governance.Domain.Exceptions;

/// <summary>
/// Thrown when a GovernanceAccount is not found. Maps to HTTP 404.
/// </summary>
public sealed class GovernanceAccountNotFoundException : NotFoundException
{
    public GovernanceAccountNotFoundException(long id)
        : base($"GovernanceAccount with Id '{id}' was not found.")
    {
    }
}
