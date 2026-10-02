namespace Taxonomy.Application.DTOs.CourseNodes;

/// <summary>
/// Summary DTO used in list responses.
/// </summary>
public sealed class CourseNodeDto
{
    public long CourseNodeId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public short? CreditCount { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
