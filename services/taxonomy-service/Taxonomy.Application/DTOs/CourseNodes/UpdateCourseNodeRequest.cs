using System.ComponentModel.DataAnnotations;

namespace Taxonomy.Application.DTOs.CourseNodes;

/// <summary>
/// Request body for updating an existing CourseNode's metadata.
/// CourseCode is intentionally excluded — it is immutable once created.
/// </summary>
public sealed class UpdateCourseNodeRequest
{
    /// <summary>Full course name. Max 300 chars.</summary>
    [Required]
    public string CourseName { get; init; } = string.Empty;

    /// <summary>Optional description. Max 2000 chars.</summary>
    public string? Description { get; init; }

    /// <summary>Number of credits. Must be between 1 and 20 if provided.</summary>
    public short? CreditCount { get; init; }

    /// <summary>Whether the course node is active.</summary>
    public bool IsActive { get; init; }
}
