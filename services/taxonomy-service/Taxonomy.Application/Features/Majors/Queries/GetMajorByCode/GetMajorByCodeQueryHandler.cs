using MediatR;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorByCode;

public class GetMajorByCodeQueryHandler : IRequestHandler<GetMajorByCodeQuery, MajorDetailDto>
{
    private readonly IMajorRepository _majorRepository;

    public GetMajorByCodeQueryHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDetailDto> Handle(GetMajorByCodeQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.MajorCode))
        {
            throw new ValidationException("Major code cannot be empty.");
        }

        var major = await _majorRepository.GetByCodeWithRelationsAsync(request.MajorCode, cancellationToken);
        if (major == null)
        {
            // If code happens to be a numeric string, fallback to ID lookup
            if (long.TryParse(request.MajorCode, out var id))
            {
                major = await _majorRepository.GetByIdWithRelationsAsync(id, cancellationToken);
            }
        }

        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorCode);
        }

        return MajorCurriculumRoadmapBuilder.BuildDetailDto(major);
    }
}
