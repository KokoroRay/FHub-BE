namespace Taxonomy.Domain.Exceptions;

/// <summary>
/// Thrown when attempting to deactivate a CourseNode that is already inactive.
/// Maps to HTTP 409 Conflict.
/// </summary>
public sealed class CourseNodeAlreadyInactiveException : TaxonomyException
{
    public long CourseNodeId { get; }

    public CourseNodeAlreadyInactiveException(long courseNodeId)
        : base($"CourseNode with Id '{courseNodeId}' is already inactive (soft-deleted).")
    {
        CourseNodeId = courseNodeId;
    }
}
