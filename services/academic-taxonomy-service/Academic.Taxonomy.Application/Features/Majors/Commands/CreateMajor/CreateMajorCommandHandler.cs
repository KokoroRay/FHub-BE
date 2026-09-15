using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
using Academic.Taxonomy.Domain.Exceptions;

namespace Academic.Taxonomy.Application.Features.Majors.Commands.CreateMajor;

public class CreateMajorCommandHandler : IRequestHandler<CreateMajorCommand, MajorDto>
{
    private readonly IMajorRepository _majorRepository;
    private readonly ICampusRepository _campusRepository;

    public CreateMajorCommandHandler(IMajorRepository majorRepository, ICampusRepository campusRepository)
    {
        _majorRepository = majorRepository;
        _campusRepository = campusRepository;
    }

    public async Task<MajorDto> Handle(CreateMajorCommand request, CancellationToken cancellationToken)
    {
        var campus = await _campusRepository.GetByIdAsync(request.Dto.CampusId, cancellationToken);
        if (campus == null)
        {
            throw new CampusNotFoundException(request.Dto.CampusId);
        }

        bool isUnique = await _majorRepository.IsNameUniqueAsync(request.Dto.MajorName, request.Dto.CampusId, null, cancellationToken);
        if (!isUnique)
        {
            throw new MajorAlreadyExistsException(request.Dto.MajorName, request.Dto.CampusId);
        }

        var major = new Major
        {
            CampusId = request.Dto.CampusId,
            MajorName = request.Dto.MajorName
        };

        await _majorRepository.AddAsync(major, cancellationToken);

        return new MajorDto
        {
            MajorId = major.MajorId,
            CampusId = major.CampusId,
            MajorName = major.MajorName,
            CampusName = campus.CampusName
        };
    }
}
