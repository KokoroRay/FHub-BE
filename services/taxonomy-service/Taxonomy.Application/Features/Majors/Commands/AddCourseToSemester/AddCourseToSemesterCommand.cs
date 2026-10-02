using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Commands.AddCourseToSemester;

public record AddCourseToSemesterCommand(
    long MajorId,
    short SemesterNumber,
    string CourseCode,
    string CourseTitle,
    short Credits = 3,
    List<string>? Prerequisites = null,
    bool IsMandatory = true
) : IRequest<MajorDetailDto>;
