using Academic.Taxonomy.Application.DTOs;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.CreateCampus;

public record CreateCampusCommand(string CampusName) : IRequest<CampusDto>;
