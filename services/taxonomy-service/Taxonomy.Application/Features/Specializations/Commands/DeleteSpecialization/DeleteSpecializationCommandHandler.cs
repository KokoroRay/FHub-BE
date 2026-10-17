using MediatR;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Specializations.Commands.DeleteSpecialization;

public class DeleteSpecializationCommandHandler : IRequestHandler<DeleteSpecializationCommand, bool>
{
    private readonly ISpecializationRepository _specializationRepository;

    public DeleteSpecializationCommandHandler(ISpecializationRepository specializationRepository)
    {
        _specializationRepository = specializationRepository;
    }

    public async Task<bool> Handle(DeleteSpecializationCommand request, CancellationToken cancellationToken)
    {
        var specialization = await _specializationRepository.GetByIdAsync(request.SpecializationId, cancellationToken);
        if (specialization == null)
        {
            throw new NotFoundException(nameof(Specialization), request.SpecializationId);
        }

        var hasCurricula = await _specializationRepository.HasLinkedCurriculaAsync(request.SpecializationId, cancellationToken);
        if (hasCurricula)
        {
            throw new ConflictException(
                $"Cannot delete Specialization '{specialization.SpecializationCode}' because it is linked to existing curricula records. " +
                "Please remove or reassign associated curricula first, or deactivate the specialization instead.");
        }

        _specializationRepository.Delete(specialization);
        await _specializationRepository.SaveChangesAsync(cancellationToken);

        return true;
    }
}
