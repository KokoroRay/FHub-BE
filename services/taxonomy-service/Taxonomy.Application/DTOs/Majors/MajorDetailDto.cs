namespace Taxonomy.Application.DTOs.Majors;

/// <summary>
/// Detailed DTO for a Major including linked campus and curriculum summaries,
/// plus the 9-semester curriculum matrix and prerequisites required by UI.
/// </summary>
public class MajorDetailDto : MajorDto
{
    public string VietnameseName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string HeadOfDepartment { get; set; } = string.Empty;
    public int TotalCreditsRequired { get; set; } = 144;
    public int DurationSemesters { get; set; } = 9;
    public int TotalCourses { get; set; }

    public int LinkedCampusesCount { get; set; }
    public int LinkedCurriculaCount { get; set; }
    public IReadOnlyList<MajorCampusSummaryDto> Campuses { get; set; } = Array.Empty<MajorCampusSummaryDto>();
    public IReadOnlyList<MajorCurriculumSummaryDto> Curricula { get; set; } = Array.Empty<MajorCurriculumSummaryDto>();

    /// <summary>
    /// 9-Semester academic roadmap matrix with courses and prerequisites.
    /// </summary>
    public IReadOnlyList<CurriculumRoadmapSemesterDto> CurriculumRoadmap { get; set; } = Array.Empty<CurriculumRoadmapSemesterDto>();
}

public class CurriculumRoadmapSemesterDto
{
    public int Semester { get; set; }
    public string SemesterName { get; set; } = string.Empty;
    public IReadOnlyList<CurriculumRoadmapCourseDto> Courses { get; set; } = Array.Empty<CurriculumRoadmapCourseDto>();
}

public class CurriculumRoadmapCourseDto
{
    public long CourseNodeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; } = 3;
    public List<string> Prerequisites { get; set; } = new();
    public bool IsMandatory { get; set; } = true;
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
