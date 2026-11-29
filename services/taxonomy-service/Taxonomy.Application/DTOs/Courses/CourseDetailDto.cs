namespace Taxonomy.Application.DTOs.Courses;

// DTO chi tiết của một môn học bao gồm tag, khung chương trình và thống kê hub (UC18.2 / WBS 16.3)
public sealed class CourseDetailDto
{
    public long CourseId { get; init; }
    public string CourseCode { get; init; } = string.Empty;
    public string CourseName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public short? CreditCount { get; init; }
    public bool IsActive { get; init; }
    public long? CreatedByStaffId { get; init; }
    public long? UpdatedByStaffId { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    public bool IsFollowing { get; init; }
    public int FollowersCount { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
    public IReadOnlyList<CourseCurriculumInfoDto> Curricula { get; init; } = Array.Empty<CourseCurriculumInfoDto>();
    public CourseHubStatsDto HubStats { get; init; } = new();
}

// DTO thông tin khung chương trình, chuyên ngành hẹp, ngành và học kỳ chứa môn học
public sealed class CourseCurriculumInfoDto
{
    public long CurriculumId { get; init; }
    public string CurriculumCode { get; init; } = string.Empty;
    public string CurriculumName { get; init; } = string.Empty;
    public long SpecializationId { get; init; }
    public string SpecializationCode { get; init; } = string.Empty;
    public string SpecializationName { get; init; } = string.Empty;
    public long MajorId { get; init; }
    public string MajorCode { get; init; } = string.Empty;
    public string MajorName { get; init; } = string.Empty;
    public short SemesterNumber { get; init; }
    public bool IsRequired { get; init; }
}

// DTO thống kê số lượng nội dung (câu hỏi, đánh giá, tài liệu, workflow) trong Course Hub
public sealed class CourseHubStatsDto
{
    public int QuestionsCount { get; init; } = 0;
    public int ReviewsCount { get; init; } = 0;
    public int StudyMaterialsCount { get; init; } = 0;
    public int WorkflowsCount { get; init; } = 0;
}

