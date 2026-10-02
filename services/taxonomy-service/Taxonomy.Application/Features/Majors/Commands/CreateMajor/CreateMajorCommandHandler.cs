using MediatR;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Domain.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.CreateMajor;

public class CreateMajorCommandHandler : IRequestHandler<CreateMajorCommand, MajorDto>
{
    private readonly IMajorRepository _majorRepository;

    public CreateMajorCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDto> Handle(CreateMajorCommand request, CancellationToken cancellationToken)
    {
        var normalizedCode = request.MajorCode.Trim().ToUpperInvariant();

        var exists = await _majorRepository.ExistsCodeAsync(normalizedCode, null, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Major with code '{normalizedCode}' already exists.");
        }

        var major = new Major
        {
            MajorCode = normalizedCode,
            MajorName = request.MajorName.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _majorRepository.AddAsync(major, cancellationToken);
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
