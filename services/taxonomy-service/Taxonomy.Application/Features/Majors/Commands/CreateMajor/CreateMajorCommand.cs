using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Commands.CreateMajor;

// Command tạo mới ngành học (Major)
public record CreateMajorCommand(
    string MajorCode,
    string MajorName,
    string? Description = null,
    bool IsActive = true
) : IRequest<MajorDto>;
