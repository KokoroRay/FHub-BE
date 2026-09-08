using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Exceptions;

namespace Academic.Taxonomy.Application.Features.Majors.Commands.UpdateMajor;

public class UpdateMajorCommandHandler : IRequestHandler<UpdateMajorCommand, MajorDto>
{
    private readonly IMajorRepository _majorRepository;
    private readonly ICampusRepository _campusRepository;

    public UpdateMajorCommandHandler(IMajorRepository majorRepository, ICampusRepository campusRepository)
    {
        _majorRepository = majorRepository;
        _campusRepository = campusRepository;
    }

    public async Task<MajorDto> Handle(UpdateMajorCommand request, CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new MajorNotFoundException(request.MajorId);
        }

        var campus = await _campusRepository.GetByIdAsync(request.Dto.CampusId, cancellationToken);
        if (campus == null)
        {
            throw new CampusNotFoundException(request.Dto.CampusId);
        }

        bool isUnique = await _majorRepository.IsNameUniqueAsync(request.Dto.MajorName, request.Dto.CampusId, request.MajorId, cancellationToken);
        if (!isUnique)
        {
            throw new MajorAlreadyExistsException(request.Dto.MajorName, request.Dto.CampusId);
        }

        major.MajorName = request.Dto.MajorName;
        major.CampusId = request.Dto.CampusId;

        await _majorRepository.UpdateAsync(major, cancellationToken);

        return new MajorDto
        {
            MajorId = major.MajorId,
            CampusId = major.CampusId,
            MajorName = major.MajorName,
            CampusName = campus.CampusName
        };
    }
}
