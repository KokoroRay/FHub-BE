using MediatR;
using Taxonomy.Application.DTOs.Specializations;

namespace Taxonomy.Application.Features.Specializations.Commands.CreateSpecialization;

public record CreateSpecializationCommand(
    long MajorId,
    string SpecializationCode,
    string SpecializationName,
    string? Description = null,
    bool IsActive = true,
    long? AdminStaffId = null
) : IRequest<SpecializationDto>;
