using MediatR;

namespace Taxonomy.Application.Features.Specializations.Commands.DeleteSpecialization;

public record DeleteSpecializationCommand(
    long SpecializationId
) : IRequest<bool>;
