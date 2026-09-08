using System.Collections.Generic;
using Academic.Taxonomy.Application.DTOs;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Majors.Queries.GetMajorsList;

public record GetMajorsListQuery(string? SearchTerm = null) : IRequest<IEnumerable<MajorDto>>;
