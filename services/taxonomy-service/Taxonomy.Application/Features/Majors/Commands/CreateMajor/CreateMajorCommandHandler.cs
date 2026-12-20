using MediatR;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.CreateMajor;

// Handler xử lý tạo mới ngành học
public class CreateMajorCommandHandler : IRequestHandler<CreateMajorCommand, MajorDto>
{
    private readonly IMajorRepository _majorRepository;

    public CreateMajorCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDto> Handle(CreateMajorCommand request, CancellationToken cancellationToken)
    {
        // Chuẩn hóa mã ngành và kiểm tra trùng lặp
        var normalizedCode = request.MajorCode.Trim().ToUpperInvariant();

        var exists = await _majorRepository.ExistsCodeAsync(normalizedCode, null, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Major with code '{normalizedCode}' already exists.");
        }

        // Khởi tạo entity Major và lưu vào cơ sở dữ liệu
        var major = new Major
        {
            MajorCode = normalizedCode,
            MajorName = request.MajorName.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _majorRepository.AddAsync(major, cancellationToken);
        await _majorRepository.SaveChangesAsync(cancellationToken);

        return new MajorDto
        {
            MajorId = major.MajorId,
            MajorCode = major.MajorCode,
            MajorName = major.MajorName,
            Description = major.Description,
            IsActive = major.IsActive,
            CreatedAt = major.CreatedAt,
            UpdatedAt = major.UpdatedAt
        };
    }
}
