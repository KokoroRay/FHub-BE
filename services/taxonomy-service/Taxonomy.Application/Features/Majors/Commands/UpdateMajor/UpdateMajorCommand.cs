using MediatR;
using Taxonomy.Application.DTOs.Majors;

namespace Taxonomy.Application.Features.Majors.Commands.UpdateMajor;

// Command cập nhật metadata ngành học (giữ cố định MajorCode để bảo toàn toàn vẹn khung chương trình)
public record UpdateMajorCommand(
    long MajorId,
    string MajorName,
    string? Description = null,
    bool IsActive = true
) : IRequest<MajorDto>;
