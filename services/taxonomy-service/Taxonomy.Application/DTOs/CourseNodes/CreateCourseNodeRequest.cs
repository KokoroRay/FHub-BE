using System.ComponentModel.DataAnnotations;

namespace Taxonomy.Application.DTOs.CourseNodes;

/// <summary>
/// Request body for creating a new CourseNode.
/// Full validation is performed via FluentValidation in the Application layer.
/// </summary>
public sealed class CreateCourseNodeRequest
{
    /// <summary>Unique course code (e.g., "PRN231", "SWP391"). Max 30 chars.</summary>
    [Required]
    public string CourseCode { get; init; } = string.Empty;

    /// <summary>Full course name. Max 300 chars.</summary>
    [Required]
    public string CourseName { get; init; } = string.Empty;

    /// <summary>Optional description. Max 2000 chars.</summary>
    public string? Description { get; init; }

    /// <summary>Number of credits. Must be between 1 and 20 if provided.</summary>
    public short? CreditCount { get; init; }

    /// <summary>Whether the course node is active. Defaults to true.</summary>
    public bool IsActive { get; init; } = true;
}
