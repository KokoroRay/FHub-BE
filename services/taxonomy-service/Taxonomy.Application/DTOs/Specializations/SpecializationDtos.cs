namespace Taxonomy.Application.DTOs.Specializations;

/// <summary>
/// Data Transfer Object representing a Specialization.
/// </summary>
public class SpecializationDto
{
    public long SpecializationId { get; set; }
    public long MajorId { get; set; }
    public string MajorCode { get; set; } = string.Empty;
    public string MajorName { get; set; } = string.Empty;
    public string SpecializationCode { get; set; } = string.Empty;
    public string SpecializationName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int CurriculaCount { get; set; }
    public long? CreatedByStaffId { get; set; }
    public long? UpdatedByStaffId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Detailed DTO for a Specialization including parent major and linked curricula.
/// </summary>
public class SpecializationDetailDto : SpecializationDto
{
    public IReadOnlyList<SpecializationCurriculumDto> Curricula { get; set; } = Array.Empty<SpecializationCurriculumDto>();
}

public class SpecializationCurriculumDto
{
    public long CurriculumId { get; set; }
    public string CurriculumCode { get; set; } = string.Empty;
    public string CurriculumName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public short EffectiveFromYear { get; set; }
    public short? EffectiveToYear { get; set; }
    public bool IsActive { get; set; }
    public int TotalCourses { get; set; }
}

/// <summary>
/// Request payload to create a new Specialization.
/// </summary>
public record CreateSpecializationRequest(
    long MajorId,
    string SpecializationCode,
    string SpecializationName,
    string? Description = null,
    bool IsActive = true
);

/// <summary>
/// Request payload to update an existing Specialization.
/// </summary>
public record UpdateSpecializationRequest(
    string SpecializationName,
    string? Description = null,
    bool IsActive = true
);
