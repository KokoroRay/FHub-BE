using MediatR;
using Taxonomy.Application.DTOs.Specializations;

namespace Taxonomy.Application.Features.Specializations.Commands.UpdateSpecialization;

public record UpdateSpecializationCommand(
    long SpecializationId,
    string SpecializationName,
    string? Description = null,
    bool IsActive = true,
    long? AdminStaffId = null
) : IRequest<SpecializationDto>;
