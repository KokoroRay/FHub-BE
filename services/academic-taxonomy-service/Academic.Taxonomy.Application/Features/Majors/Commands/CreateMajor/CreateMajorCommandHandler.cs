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

        var code = !string.IsNullOrWhiteSpace(request.Dto.MajorCode)
            ? request.Dto.MajorCode.Trim()
            : request.Dto.MajorName.Trim().ToUpper().Replace(" ", "_");

        if (code.Length > 20) code = code.Substring(0, 20);

        var major = new Major
        {
            MajorCode = code,
            MajorName = request.Dto.MajorName.Trim(),
            Description = request.Dto.Description
        };

        major.CampusMajors.Add(new CampusMajor
        {
            CampusId = request.Dto.CampusId,
            Major = major,
            IsActive = true
        });

        await _majorRepository.AddAsync(major, cancellationToken);

        return new MajorDto
        {
            MajorId = major.MajorId,
            MajorCode = major.MajorCode,
            MajorName = major.MajorName,
            Description = major.Description,
            IsActive = major.IsActive,
            CampusId = request.Dto.CampusId,
            CampusName = campus.CampusName
        };
    }
}
