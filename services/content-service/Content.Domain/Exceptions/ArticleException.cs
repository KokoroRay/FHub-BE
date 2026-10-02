namespace Content.Domain.Exceptions;

public sealed class ArticleException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
