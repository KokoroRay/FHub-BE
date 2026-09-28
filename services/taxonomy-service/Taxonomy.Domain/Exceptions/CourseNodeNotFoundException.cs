namespace Taxonomy.Domain.Exceptions;

/// <summary>
/// Thrown when a CourseNode with the specified identifier is not found in the repository.
/// Maps to HTTP 404 Not Found.
/// </summary>
public sealed class CourseNodeNotFoundException : TaxonomyException
{
    public long CourseNodeId { get; }

    public CourseNodeNotFoundException(long courseNodeId)
        : base($"CourseNode with Id '{courseNodeId}' was not found.")
    {
        CourseNodeId = courseNodeId;
    }

    public CourseNodeNotFoundException(string message)
        : base(message)
    {
    }
}
