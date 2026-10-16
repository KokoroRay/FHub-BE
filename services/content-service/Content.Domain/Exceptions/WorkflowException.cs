namespace Content.Domain.Exceptions;

public sealed class WorkflowException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
