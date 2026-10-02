using MediatR;
using Taxonomy.Application.DTOs;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorById;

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
            throw new NotFoundException($"Major with ID {request.MajorId} not found.");
        }

        return new MajorDto
        {
            MajorId = major.MajorId,
            MajorCode = major.MajorCode,
            MajorName = major.MajorName,
            Description = major.Description,
            IsActive = major.IsActive,
            CreatedAt = major.CreatedAt,
            UpdatedAt = major.UpdatedAt
        };
    }
}
