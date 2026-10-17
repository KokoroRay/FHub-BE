using MediatR;
using Taxonomy.Application.DTOs.Specializations;

namespace Taxonomy.Application.Features.Specializations.Queries.GetSpecializationById;

public record GetSpecializationByIdQuery(
    long SpecializationId
) : IRequest<SpecializationDetailDto>;
