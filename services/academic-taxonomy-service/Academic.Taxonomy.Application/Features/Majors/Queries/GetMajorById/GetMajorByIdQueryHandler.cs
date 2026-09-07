using System.Threading;
using System.Threading.Tasks;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Exceptions;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Majors.Queries.GetMajorById;

public class GetMajorByIdQueryHandler : IRequestHandler<GetMajorByIdQuery, MajorDto>
{
    private readonly IMajorRepository _majorRepository;

    public GetMajorByIdQueryHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDto> Handle(GetMajorByIdQuery request, CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new MajorNotFoundException(request.MajorId);
        }

        return new MajorDto
        {
            MajorId = major.MajorId,
            CampusId = major.CampusId,
            MajorName = major.MajorName,
            CampusName = major.Campus?.CampusName
        };
    }
}
