using System.Collections.Generic;
using Academic.Taxonomy.Application.DTOs;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Queries.GetCampusesList;

public record GetCampusesListQuery(string? SearchTerm = null) : IRequest<IEnumerable<CampusDto>>;
