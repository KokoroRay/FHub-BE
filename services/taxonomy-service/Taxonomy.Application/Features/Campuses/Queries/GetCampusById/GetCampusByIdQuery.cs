using MediatR;
using Taxonomy.Application.DTOs;

namespace Taxonomy.Application.Features.Campuses.Queries.GetCampusById;

public record GetCampusByIdQuery(long CampusId) : IRequest<CampusDto>;
