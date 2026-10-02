namespace Taxonomy.Application.DTOs.Majors;

/// <summary>
/// Data Transfer Object representing a Major.
/// </summary>
public class MajorDto
{
    public long MajorId { get; set; }
    public string MajorCode { get; set; } = string.Empty;
    public string MajorName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
