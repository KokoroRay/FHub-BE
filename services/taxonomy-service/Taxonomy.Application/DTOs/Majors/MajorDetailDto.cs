namespace Taxonomy.Application.DTOs.Majors;

/// <summary>
/// Detailed DTO for a Major including linked campus and curriculum summaries.
/// </summary>
public class MajorDetailDto : MajorDto
{
    public int LinkedCampusesCount { get; set; }
    public int LinkedCurriculaCount { get; set; }
    public IReadOnlyList<MajorCampusSummaryDto> Campuses { get; set; } = Array.Empty<MajorCampusSummaryDto>();
    public IReadOnlyList<MajorCurriculumSummaryDto> Curricula { get; set; } = Array.Empty<MajorCurriculumSummaryDto>();
}

public class MajorCampusSummaryDto
{
    public long CampusId { get; set; }
    public string CampusCode { get; set; } = string.Empty;
    public string CampusName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class MajorCurriculumSummaryDto
{
    public long CurriculumId { get; set; }
    public string CurriculumCode { get; set; } = string.Empty;
    public string CurriculumName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
