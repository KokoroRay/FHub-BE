namespace Content.Domain.Exceptions;

/// <summary>
/// Domain exception for Series Management operations.
/// </summary>
public sealed class SeriesException(string code, string message)
    : Exception(message)
{
    public string Code { get; } = code;
}
