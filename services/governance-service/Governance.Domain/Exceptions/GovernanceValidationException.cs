namespace Governance.Domain.Exceptions;

/// <summary>
/// Thrown when one or more validation rules fail. Maps to HTTP 400.
/// </summary>
public sealed class GovernanceValidationException : GovernanceException
{
    public IDictionary<string, string[]> Errors { get; }

    public GovernanceValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }

    public GovernanceValidationException(string field, string error)
        : base(error)
    {
        Errors = new Dictionary<string, string[]>
        {
            { field, new[] { error } }
        };
    }
}
