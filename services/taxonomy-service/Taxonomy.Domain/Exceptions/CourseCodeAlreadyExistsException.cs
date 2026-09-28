namespace Taxonomy.Domain.Exceptions;

/// <summary>
/// Thrown when attempting to create a CourseNode with a CourseCode that already exists.
/// Maps to HTTP 409 Conflict.
/// </summary>
public sealed class CourseCodeAlreadyExistsException : ConflictException
{
    public string CourseCode { get; }

    public CourseCodeAlreadyExistsException(string courseCode)
        : base($"A CourseNode with CourseCode '{courseCode}' already exists.")
    {
        CourseCode = courseCode;
    }
}
