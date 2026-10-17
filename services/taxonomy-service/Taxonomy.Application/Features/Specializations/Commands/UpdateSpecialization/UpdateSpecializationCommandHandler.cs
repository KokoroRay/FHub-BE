using MediatR;
using Taxonomy.Application.DTOs.Specializations;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Specializations.Commands.UpdateSpecialization;

public class UpdateSpecializationCommandHandler : IRequestHandler<UpdateSpecializationCommand, SpecializationDto>
{
    private readonly ISpecializationRepository _specializationRepository;

    public UpdateSpecializationCommandHandler(ISpecializationRepository specializationRepository)
    {
        _specializationRepository = specializationRepository;
    }

    public async Task<SpecializationDto> Handle(UpdateSpecializationCommand request, CancellationToken cancellationToken)
    {
        var specialization = await _specializationRepository.GetByIdWithRelationsAsync(request.SpecializationId, cancellationToken);
        if (specialization == null)
        {
            throw new NotFoundException(nameof(Specialization), request.SpecializationId);
        }

        specialization.SpecializationName = request.SpecializationName.Trim();
        specialization.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        specialization.IsActive = request.IsActive;
        specialization.UpdatedByStaffId = request.AdminStaffId;
        specialization.UpdatedAt = DateTime.UtcNow;

        _specializationRepository.Update(specialization);
        await _specializationRepository.SaveChangesAsync(cancellationToken);

        return new SpecializationDto
        {
            SpecializationId = specialization.SpecializationId,
            MajorId = specialization.MajorId,
            MajorCode = specialization.Major?.MajorCode ?? string.Empty,
            MajorName = specialization.Major?.MajorName ?? string.Empty,
            SpecializationCode = specialization.SpecializationCode,
            SpecializationName = specialization.SpecializationName,
            Description = specialization.Description,
            IsActive = specialization.IsActive,
            CurriculaCount = specialization.Curricula?.Count ?? 0,
            CreatedByStaffId = specialization.CreatedByStaffId,
            UpdatedByStaffId = specialization.UpdatedByStaffId,
            CreatedAt = specialization.CreatedAt,
            UpdatedAt = specialization.UpdatedAt
        };
    }
}
