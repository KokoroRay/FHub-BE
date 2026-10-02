using MediatR;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorById;

public class GetMajorByIdQueryHandler : IRequestHandler<GetMajorByIdQuery, MajorDetailDto>
{
    private readonly IMajorRepository _majorRepository;

    public GetMajorByIdQueryHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDetailDto> Handle(GetMajorByIdQuery request, CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdWithRelationsAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        return MajorCurriculumRoadmapBuilder.BuildDetailDto(major);
    }
}
