using MediatR;

namespace Academic.Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;

public record DeleteCampusCommand(int CampusId) : IRequest<bool>;
