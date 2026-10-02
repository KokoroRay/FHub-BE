using MediatR;
using Taxonomy.Application.DTOs;

namespace Taxonomy.Application.Features.Majors.Commands.UpdateMajor;

public record UpdateMajorCommand : IRequest<MajorDto>
{
    public long MajorId { get; init; }
    public string MajorCode { get; init; } = string.Empty;
    public string MajorName { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
