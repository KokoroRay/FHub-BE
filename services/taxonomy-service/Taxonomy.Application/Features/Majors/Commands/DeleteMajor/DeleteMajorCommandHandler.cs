using MediatR;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.DeleteMajor;

public class DeleteMajorCommandHandler : IRequestHandler<DeleteMajorCommand>
{
    private readonly IMajorRepository _majorRepository;

    public DeleteMajorCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task Handle(DeleteMajorCommand request, CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException($"Major with ID {request.MajorId} not found.");
        }

        var hasDependencies = await _majorRepository.HasDependenciesAsync(request.MajorId, cancellationToken);
        if (hasDependencies)
        {
            throw new ConflictException($"Cannot delete major with ID {request.MajorId} because it is associated with existing campuses or curricula.");
        }

        _majorRepository.Delete(major);
        await _majorRepository.SaveChangesAsync(cancellationToken);
    }
}
