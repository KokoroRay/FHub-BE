using MediatR;
using Taxonomy.Application.DTOs;

namespace Taxonomy.Application.Features.Campuses.Commands.CreateCampus;

public record CreateCampusCommand : IRequest<CampusDto>
{
    public string CampusCode { get; init; } = string.Empty;
    public string CampusName { get; init; } = string.Empty;
    public string? Address { get; init; }
    public string City { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
