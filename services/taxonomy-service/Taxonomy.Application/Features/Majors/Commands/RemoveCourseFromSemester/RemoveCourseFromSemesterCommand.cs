using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Commands.RemoveCourseFromSemester;

public record RemoveCourseFromSemesterCommand(
    long MajorId,
    short SemesterNumber,
    string CourseCode
) : IRequest<MajorDetailDto>;
