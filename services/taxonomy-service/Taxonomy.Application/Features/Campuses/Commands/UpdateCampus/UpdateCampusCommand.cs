using MediatR;
using Taxonomy.Application.DTOs.Campuses;

namespace Taxonomy.Application.Features.Campuses.Commands.UpdateCampus;

// Command cập nhật thông tin cơ sở đào tạo (Campus)
public record UpdateCampusCommand : IRequest<CampusDto>
{
    public long CampusId { get; init; }
    public string CampusCode { get; init; } = string.Empty;
    public string CampusName { get; init; } = string.Empty;
    public string? Address { get; init; }
    public string City { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; }
}
