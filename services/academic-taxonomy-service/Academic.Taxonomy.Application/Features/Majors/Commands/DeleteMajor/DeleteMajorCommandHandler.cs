using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Academic.Taxonomy.Application.Interfaces;
using Academic.Taxonomy.Domain.Exceptions;

namespace Academic.Taxonomy.Application.Features.Majors.Commands.DeleteMajor;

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
            throw new MajorNotFoundException(request.MajorId);
        }

        bool isInUse = await _majorRepository.IsInUseAsync(request.MajorId, cancellationToken);
        if (isInUse)
        {
            throw new MajorInUseException(request.MajorId);
        }

        await _majorRepository.DeleteAsync(major, cancellationToken);

        return true;
    }
}
