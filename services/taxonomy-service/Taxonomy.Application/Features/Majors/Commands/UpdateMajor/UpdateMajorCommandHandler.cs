using MediatR;
using Taxonomy.Application.DTOs;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.UpdateMajor;

public class UpdateMajorCommandHandler : IRequestHandler<UpdateMajorCommand, MajorDto>
{
    private readonly IMajorRepository _majorRepository;

    public UpdateMajorCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDto> Handle(UpdateMajorCommand request, CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException($"Major with ID {request.MajorId} not found.");
        }

        var normalizedCode = request.MajorCode.Trim().ToUpperInvariant();
        var exists = await _majorRepository.ExistsCodeAsync(normalizedCode, request.MajorId, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Major with code '{normalizedCode}' already exists.");
        }

        major.MajorCode = normalizedCode;
        major.MajorName = request.MajorName.Trim();
        major.Description = request.Description?.Trim();
        major.IsActive = request.IsActive;
        major.UpdatedAt = DateTime.UtcNow;

        _majorRepository.Update(major);
        await _majorRepository.SaveChangesAsync(cancellationToken);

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
