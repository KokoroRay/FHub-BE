using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Commands.UpdateMajor;

/// <summary>
/// Command to update an existing Major's metadata.
/// Note: MajorCode is immutable to maintain referential and curriculum integrity.
/// </summary>
public record UpdateMajorCommand(
    long MajorId,
    string MajorName,
    string? Description = null,
    bool IsActive = true
) : IRequest<MajorDto>;
