using Academic.Taxonomy.Application.DTOs;
using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

public record UpdateCampusCommand(int CampusId, string CampusName) : IRequest<CampusDto>;
