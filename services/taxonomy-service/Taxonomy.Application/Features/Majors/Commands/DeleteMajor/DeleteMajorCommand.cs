using MediatR;

namespace Taxonomy.Application.Features.Majors.Commands.DeleteMajor;

// Command xóa ngành học theo ID (chặn xóa nếu còn liên kết với cơ sở hoặc khung chương trình)
public record DeleteMajorCommand(long MajorId) : IRequest<bool>;
