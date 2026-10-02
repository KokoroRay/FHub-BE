using MediatR;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.RemoveCourseFromSemester;

public class RemoveCourseFromSemesterCommandHandler : IRequestHandler<RemoveCourseFromSemesterCommand, MajorDetailDto>
{
    private readonly IMajorRepository _majorRepository;

    public RemoveCourseFromSemesterCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDetailDto> Handle(RemoveCourseFromSemesterCommand request, CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        var removed = await _majorRepository.RemoveCourseFromCurriculumAsync(
            request.MajorId,
            request.SemesterNumber,
            request.CourseCode,
            cancellationToken);

        if (!removed)
        {
            throw new NotFoundException(nameof(CourseNode), request.CourseCode);
        }

        var updated = await _majorRepository.GetByIdWithRelationsAsync(request.MajorId, cancellationToken);
        return MajorCurriculumRoadmapBuilder.BuildDetailDto(updated!);
    }
}
