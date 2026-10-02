using MediatR;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.AddCourseToSemester;

public class AddCourseToSemesterCommandHandler : IRequestHandler<AddCourseToSemesterCommand, MajorDetailDto>
{
    private readonly IMajorRepository _majorRepository;

    public AddCourseToSemesterCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDetailDto> Handle(AddCourseToSemesterCommand request, CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        if (request.SemesterNumber < 1 || request.SemesterNumber > 9)
        {
            throw new ValidationException("Semester number must be between 1 and 9.");
        }

        if (string.IsNullOrWhiteSpace(request.CourseCode))
        {
            throw new ValidationException("Course code cannot be empty.");
        }

        await _majorRepository.AddCourseToCurriculumAsync(
            request.MajorId,
            request.SemesterNumber,
            request.CourseCode,
            string.IsNullOrWhiteSpace(request.CourseTitle) ? request.CourseCode : request.CourseTitle,
            request.Credits <= 0 ? (short)3 : request.Credits,
            request.Prerequisites,
            request.IsMandatory,
            cancellationToken);

        var updated = await _majorRepository.GetByIdWithRelationsAsync(request.MajorId, cancellationToken);
        return MajorCurriculumRoadmapBuilder.BuildDetailDto(updated!);
    }
}
