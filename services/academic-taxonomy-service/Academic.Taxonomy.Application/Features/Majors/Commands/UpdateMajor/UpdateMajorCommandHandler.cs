using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Academic.Taxonomy.Application.DTOs;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Entities;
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

        major.MajorName = request.Dto.MajorName.Trim();
        if (!string.IsNullOrWhiteSpace(request.Dto.MajorCode))
        {
            var code = request.Dto.MajorCode.Trim();
            if (code.Length > 20) code = code.Substring(0, 20);
            major.MajorCode = code;
        }
        major.Description = request.Dto.Description;
        major.UpdatedAt = DateTime.UtcNow;

        var existingCampusMajor = major.CampusMajors.FirstOrDefault(cm => cm.CampusId == request.Dto.CampusId);
        if (existingCampusMajor == null)
        {
            major.CampusMajors.Clear();
            major.CampusMajors.Add(new CampusMajor
            {
                CampusId = request.Dto.CampusId,
                MajorId = major.MajorId,
                IsActive = true
            });
        }

        await _majorRepository.UpdateAsync(major, cancellationToken);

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
