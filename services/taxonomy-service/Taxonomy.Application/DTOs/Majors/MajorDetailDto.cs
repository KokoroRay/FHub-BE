namespace Taxonomy.Application.DTOs.Majors;

// DTO chi tiết ngành học gồm cơ sở liên kết, khung chương trình và lộ trình đào tạo 9 học kỳ kèm môn tiên quyết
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

    // Lộ trình học tập 9 học kỳ kèm danh sách môn học và môn tiên quyết
    public IReadOnlyList<CurriculumRoadmapSemesterDto> CurriculumRoadmap { get; set; } = Array.Empty<CurriculumRoadmapSemesterDto>();
}

// DTO biểu diễn một học kỳ trong lộ trình chương trình đào tạo
public class CurriculumRoadmapSemesterDto
{
    public int Semester { get; set; }
    public string SemesterName { get; set; } = string.Empty;
    public IReadOnlyList<CurriculumRoadmapCourseDto> Courses { get; set; } = Array.Empty<CurriculumRoadmapCourseDto>();
}

// DTO biểu diễn một môn học thuộc học kỳ trong lộ trình đào tạo
public class CurriculumRoadmapCourseDto
{
    public long CourseNodeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; } = 3;
    public List<string> Prerequisites { get; set; } = new();
    public bool IsMandatory { get; set; } = true;
}

// DTO tóm tắt cơ sở đào tạo có liên kết với ngành học
public class MajorCampusSummaryDto
{
    public long CampusId { get; set; }
    public string CampusCode { get; set; } = string.Empty;
    public string CampusName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

// DTO tóm tắt khung chương trình đào tạo thuộc ngành học
public class MajorCurriculumSummaryDto
{
    public long CurriculumId { get; set; }
    public string CurriculumCode { get; set; } = string.Empty;
    public string CurriculumName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
