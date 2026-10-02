using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Commands.CreateMajor;

/// <summary>
/// Command to create a new Major taxonomy entity.
/// </summary>
public record CreateMajorCommand(
    string MajorCode,
    string MajorName,
    string? Description = null,
    bool IsActive = true
) : IRequest<MajorDto>;
