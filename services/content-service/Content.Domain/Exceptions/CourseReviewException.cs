namespace Content.Domain.Exceptions;

public sealed class CourseReviewException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
