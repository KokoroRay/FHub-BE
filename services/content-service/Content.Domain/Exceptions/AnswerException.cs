namespace Content.Domain.Exceptions;

/// <summary>
/// Domain exception for Question and Alumni Expert Answer operations.
/// </summary>
public sealed class AnswerException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

