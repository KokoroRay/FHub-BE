namespace Content.Domain.Exceptions;

public sealed class QuestionException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
