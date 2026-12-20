using MediatR;
using Taxonomy.Application.DTOs.Campuses;

namespace Taxonomy.Application.Features.Campuses.Commands.CreateCampus;

// Command tạo mới cơ sở đào tạo (Campus)
public record CreateCampusCommand : IRequest<CampusDto>
{
    public string CampusCode { get; init; } = string.Empty;
    public string CampusName { get; init; } = string.Empty;
    public string? Address { get; init; }
    public string City { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
