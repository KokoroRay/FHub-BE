using MediatR;

namespace Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;

public record DeleteCampusCommand(long CampusId) : IRequest<bool>;
