using MediatR;

namespace Taxonomy.Application.Features.Campuses.Commands.DeleteCampus;

// Command xóa cơ sở đào tạo theo CampusId
public record DeleteCampusCommand(long CampusId) : IRequest<bool>;
