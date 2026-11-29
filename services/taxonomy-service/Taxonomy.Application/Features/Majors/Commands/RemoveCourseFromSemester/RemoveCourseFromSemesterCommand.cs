using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Commands.RemoveCourseFromSemester;

// Command gỡ môn học khỏi một học kỳ trong khung chương trình của ngành
public record RemoveCourseFromSemesterCommand(
    long MajorId,
    short SemesterNumber,
    string CourseCode
) : IRequest<MajorDetailDto>;
