namespace Taxonomy.Application.DTOs.Majors;

// Payload yêu cầu tạo mới ngành học
public record CreateMajorRequest(
    string MajorCode,
    string MajorName,
    string? Description = null,
    bool IsActive = true
);

// Payload yêu cầu cập nhật thông tin ngành học hiện có
public record UpdateMajorRequest(
    string MajorName,
    string? Description = null,
    bool IsActive = true,
    string? VietnameseName = null,
    string? Department = null,
    string? HeadOfDepartment = null,
    int? TotalCreditsRequired = null
);

// Payload yêu cầu thêm môn học vào một học kỳ cụ thể trong khung chương trình của ngành
public record AddCourseToSemesterRequest(
    short SemesterNumber,
    string CourseCode,
    string CourseTitle,
    short Credits = 3,
    List<string>? Prerequisites = null,
    bool IsMandatory = true
);
