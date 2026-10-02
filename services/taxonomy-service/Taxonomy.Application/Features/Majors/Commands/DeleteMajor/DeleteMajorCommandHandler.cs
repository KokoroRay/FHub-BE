using MediatR;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.DeleteMajor;

public class DeleteMajorCommandHandler : IRequestHandler<DeleteMajorCommand, bool>
{
    private readonly IMajorRepository _majorRepository;

    public DeleteMajorCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<bool> Handle(DeleteMajorCommand request, CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        var hasAssociations = await _majorRepository.HasLinkedAssociationsAsync(request.MajorId, cancellationToken);
        if (hasAssociations)
        {
            throw new ConflictException(
                $"Cannot delete Major '{major.MajorCode}' because it is linked to existing campus or curriculum records. " +
                "Please remove or reassign associated records first, or deactivate the major instead.");
        }

        _majorRepository.Delete(major);
        await _majorRepository.SaveChangesAsync(cancellationToken);

        return true;
    }
}
