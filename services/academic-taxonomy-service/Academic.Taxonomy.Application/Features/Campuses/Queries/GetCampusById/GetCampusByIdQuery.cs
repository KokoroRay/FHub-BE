using Academic.Taxonomy.Application.DTOs;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Queries.GetCampusById;

public record GetCampusByIdQuery(int CampusId) : IRequest<CampusDto>;
