using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;

namespace Taxonomy.Application.Features.Majors;

// Helper xây dựng MajorDetailDto đầy đủ kèm lộ trình đào tạo 9 học kỳ và môn tiên quyết
public static class MajorCurriculumRoadmapBuilder
{
    // Tổng hợp thông tin cơ sở, khung chương trình và lộ trình 9 học kỳ của một ngành học
    public static MajorDetailDto BuildDetailDto(Major major)
    {
        // Ánh xạ danh sách cơ sở đào tạo đang liên kết với ngành
        var campusSummaries = major.CampusMajors?
            .Where(cm => cm.Campus != null)
            .Select(cm => new MajorCampusSummaryDto
            {
                CampusId = cm.CampusId,
                CampusCode = cm.Campus!.CampusCode,
                CampusName = cm.Campus.CampusName,
                City = cm.Campus.City,
                IsActive = cm.IsActive && cm.Campus.IsActive
            })
            .ToList() ?? new List<MajorCampusSummaryDto>();

        // Ánh xạ danh sách khung chương trình thuộc ngành
        var curriculumSummaries = major.Curricula?
            .Select(c => new MajorCurriculumSummaryDto
            {
                CurriculumId = c.CurriculumId,
                CurriculumCode = c.CurriculumCode,
                CurriculumName = c.CurriculumName,
                IsActive = c.IsActive
            })
            .ToList() ?? new List<MajorCurriculumSummaryDto>();

        // Thiết lập metadata mặc định (tên tiếng Việt, khoa, trưởng bộ môn, tổng tín chỉ) theo mã ngành
        var code = major.MajorCode.ToUpperInvariant();
        var (vnName, dept, head, credits) = code switch
        {
            "SE" => ("Kỹ thuật phần mềm", "Công nghệ thông tin", "TS. Kiều Trọng Khánh", 144),
            "IA" => ("An toàn thông tin", "An toàn thông tin", "TS. Phạm Văn Hiệp", 144),
            "IS" => ("Hệ thống thông tin", "Công nghệ thông tin", "TS. Trần Trọng Hiếu", 144),
            "AI" => ("Trí tuệ nhân tạo", "Khoa học máy tính", "TS. Nguyễn Kim Anh", 144),
            "GD" => ("Thiết kế mỹ thuật số", "Thiết kế đồ họa", "ThS. Lê Hoàng Tuấn", 140),
            _ => (major.MajorName, "Khoa Công nghệ thông tin", "Ban Chủ nhiệm Bộ môn", 144)
        };

        // Gom toàn bộ môn học từ các khung chương trình của ngành
        var dbCourses = major.Curricula?
            .SelectMany(c => c.CurriculumCourses ?? Enumerable.Empty<CurriculumCourse>())
            .ToList() ?? new List<CurriculumCourse>();

        var roadmap = new List<CurriculumRoadmapSemesterDto>();

        // Xây dựng đủ 9 học kỳ (từ học kỳ 1 đến học kỳ 9)
        for (int sem = 1; sem <= 9; sem++)
        {
            var semName = sem switch
            {
                1 => "Học kỳ 1 (Foundation)",
                2 => "Học kỳ 2 (Core Java)",
                3 => "Học kỳ 3 (DSA & DB)",
                4 => "Học kỳ 4 (Web & Testing)",
                5 => "Học kỳ 5 (.NET Track & OJT Prep)",
                6 => "Học kỳ 6 (On-the-Job Training - OJT)",
                7 => "Học kỳ 7 (Enterprise Architecture)",
                8 => "Học kỳ 8 (Advanced Electives)",
                9 => "Học kỳ 9 (Capstone Project)",
                _ => $"Học kỳ {sem}"
            };

            var semCourses = dbCourses
                .Where(cc => cc.SemesterNumber == sem && cc.CourseNode != null)
                .OrderBy(cc => cc.DisplayOrder ?? 0)
                .Select(cc => new CurriculumRoadmapCourseDto
                {
                    CourseNodeId = cc.CourseNodeId,
                    Code = cc.CourseNode.CourseCode,
                    Title = cc.CourseNode.CourseName,
                    Credits = cc.CourseNode.CreditCount ?? 3,
                    Prerequisites = ExtractPrerequisites(cc.CourseNode.Description),
                    IsMandatory = cc.IsRequired
                })
                .ToList();

            // Dùng danh sách môn mẫu mặc định cho ngành SE nếu DB chưa gắn môn học nào
            if (semCourses.Count == 0 && dbCourses.Count == 0 && code == "SE")
            {
                semCourses = GetDefaultSeCoursesForSemester(sem);
            }

            roadmap.Add(new CurriculumRoadmapSemesterDto
            {
                Semester = sem,
                SemesterName = semName,
                Courses = semCourses
            });
        }

        var totalCoursesCount = roadmap.Sum(r => r.Courses.Count);

        return new MajorDetailDto
        {
            MajorId = major.MajorId,
            MajorCode = major.MajorCode,
            MajorName = major.MajorName,
            Description = major.Description,
            IsActive = major.IsActive,
            CreatedAt = major.CreatedAt,
            UpdatedAt = major.UpdatedAt,
            VietnameseName = vnName,
            Department = dept,
            HeadOfDepartment = head,
            TotalCreditsRequired = credits,
            DurationSemesters = 9,
            TotalCourses = totalCoursesCount > 0 ? totalCoursesCount : 48,
            LinkedCampusesCount = campusSummaries.Count,
            LinkedCurriculaCount = curriculumSummaries.Count,
            Campuses = campusSummaries,
            Curricula = curriculumSummaries,
            CurriculumRoadmap = roadmap
        };
    }

    // Trích xuất danh sách mã môn tiên quyết từ đoạn "Prereq: ..." trong mô tả môn học
    private static List<string> ExtractPrerequisites(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return new List<string>();

        var idx = description.IndexOf("Prereq:", StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return new List<string>();

        var sub = description.Substring(idx + 7);
        var endIdx = sub.IndexOf(']');
        if (endIdx >= 0) sub = sub.Substring(0, endIdx);

        return sub.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => s.ToUpperInvariant())
            .ToList();
    }

    // Trả về danh sách môn học mẫu mặc định theo từng học kỳ cho ngành Kỹ thuật phần mềm (SE)
    private static List<CurriculumRoadmapCourseDto> GetDefaultSeCoursesForSemester(int semester) => semester switch
    {
        1 => new List<CurriculumRoadmapCourseDto>
        {
            new() { Code = "PRF192", Title = "Programming Fundamentals (C)", Credits = 3, Prerequisites = new(), IsMandatory = true },
            new() { Code = "CEA201", Title = "Computer Organization & Architecture", Credits = 3, Prerequisites = new(), IsMandatory = true },
            new() { Code = "MAE101", Title = "Mathematics for Engineering", Credits = 3, Prerequisites = new(), IsMandatory = true },
            new() { Code = "CSI104", Title = "Introduction to Computer Science", Credits = 3, Prerequisites = new(), IsMandatory = true }
        },
        2 => new List<CurriculumRoadmapCourseDto>
        {
            new() { Code = "PRO192", Title = "Object-Oriented Programming (Java)", Credits = 3, Prerequisites = new() { "PRF192" }, IsMandatory = true },
            new() { Code = "MAD101", Title = "Discrete Mathematics", Credits = 3, Prerequisites = new() { "MAE101" }, IsMandatory = true },
            new() { Code = "OSG202", Title = "Operating Systems", Credits = 3, Prerequisites = new() { "CEA201" }, IsMandatory = true },
            new() { Code = "NWC203", Title = "Computer Networking", Credits = 3, Prerequisites = new(), IsMandatory = true }
        },
        3 => new List<CurriculumRoadmapCourseDto>
        {
            new() { Code = "CSD201", Title = "Data Structures and Algorithms", Credits = 3, Prerequisites = new() { "PRO192" }, IsMandatory = true },
            new() { Code = "DBI202", Title = "Database Systems (SQL Server)", Credits = 3, Prerequisites = new(), IsMandatory = true },
            new() { Code = "MAS291", Title = "Probability and Statistics", Credits = 3, Prerequisites = new() { "MAE101" }, IsMandatory = true },
            new() { Code = "JPD113", Title = "Japanese Elementary 1", Credits = 3, Prerequisites = new(), IsMandatory = false }
        },
        4 => new List<CurriculumRoadmapCourseDto>
        {
            new() { Code = "PRJ301", Title = "Java Web Application Development", Credits = 3, Prerequisites = new() { "CSD201", "DBI202" }, IsMandatory = true },
            new() { Code = "SWE201c", Title = "Introduction to Software Engineering", Credits = 3, Prerequisites = new(), IsMandatory = true },
            new() { Code = "SWT301", Title = "Software Testing", Credits = 3, Prerequisites = new() { "SWE201c" }, IsMandatory = true }
        },
        5 => new List<CurriculumRoadmapCourseDto>
        {
            new() { Code = "PRN211", Title = "Basic Cross-Platform .NET", Credits = 3, Prerequisites = new() { "PRO192", "DBI202" }, IsMandatory = true },
            new() { Code = "SWP391", Title = "Application Development Project", Credits = 3, Prerequisites = new() { "PRJ301", "SWE201c" }, IsMandatory = true },
            new() { Code = "SWR302", Title = "Software Requirement Engineering", Credits = 3, Prerequisites = new() { "SWE201c" }, IsMandatory = true }
        },
        6 => new List<CurriculumRoadmapCourseDto>
        {
            new() { Code = "OJT401", Title = "Enterprise Internship at Tech Corporation", Credits = 10, Prerequisites = new() { "SWP391" }, IsMandatory = true }
        },
        7 => new List<CurriculumRoadmapCourseDto>
        {
            new() { Code = "PRN231", Title = "Building Cross-Platform Web API with .NET", Credits = 3, Prerequisites = new() { "PRN211" }, IsMandatory = true },
            new() { Code = "PRM392", Title = "Mobile Programming (Flutter/Android)", Credits = 3, Prerequisites = new() { "PRO192" }, IsMandatory = true },
            new() { Code = "SWD392", Title = "Software Architecture & Design Patterns", Credits = 3, Prerequisites = new() { "SWP391" }, IsMandatory = true }
        },
        8 => new List<CurriculumRoadmapCourseDto>
        {
            new() { Code = "PRN221", Title = "Advanced Cross-Platform .NET with Razor/Blazor", Credits = 3, Prerequisites = new() { "PRN231" }, IsMandatory = true },
            new() { Code = "WDM201", Title = "Web Data Mining & Analytics", Credits = 3, Prerequisites = new() { "CSD201" }, IsMandatory = false }
        },
        9 => new List<CurriculumRoadmapCourseDto>
        {
            new() { Code = "CAP501", Title = "Graduation Capstone Project / Thesis", Credits = 10, Prerequisites = new() { "PRN231", "SWD392" }, IsMandatory = true }
        },
        _ => new List<CurriculumRoadmapCourseDto>()
    };
}
