using MediatR;
using Taxonomy.Application.DTOs.Common;
using Taxonomy.Application.DTOs.Specializations;

namespace Taxonomy.Application.Features.Specializations.Queries.GetSpecializationsList;

public record GetSpecializationsListQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? SearchTerm = null,
    long? MajorId = null,
    bool? IsActive = null
) : IRequest<PagedResult<SpecializationDto>>;
