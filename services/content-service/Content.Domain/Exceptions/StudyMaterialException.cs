namespace Content.Domain.Exceptions;

public sealed class StudyMaterialException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

