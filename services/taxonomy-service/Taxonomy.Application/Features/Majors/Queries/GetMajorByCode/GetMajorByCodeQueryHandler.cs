using MediatR;
using Taxonomy.Application.Common;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Majors.Queries.GetMajorByCode;

// Handler xử lý truy vấn chi tiết ngành học theo mã ngành (hỗ trợ fallback theo ID số)
public class GetMajorByCodeQueryHandler : IRequestHandler<GetMajorByCodeQuery, MajorDetailDto>
{
    private readonly IMajorRepository _majorRepository;

    public GetMajorByCodeQueryHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDetailDto> Handle(GetMajorByCodeQuery request, CancellationToken cancellationToken)
    {
        // Kiểm tra mã ngành không được rỗng
        if (string.IsNullOrWhiteSpace(request.MajorCode))
        {
            throw new ValidationException("Major code cannot be empty.");
        }

        // Tìm ngành học theo mã kèm toàn bộ quan hệ liên kết
        var major = await _majorRepository.GetByCodeWithRelationsAsync(request.MajorCode, cancellationToken);
        if (major == null)
        {
            // Nếu chuỗi truyền vào là ID dạng số thì thử tra cứu lại theo khóa chính
            if (long.TryParse(request.MajorCode, out var id))
            {
                major = await _majorRepository.GetByIdWithRelationsAsync(id, cancellationToken);
            }
        }

        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorCode);
        }

        // Dựng DTO chi tiết kèm lộ trình 9 học kỳ
        return MajorCurriculumRoadmapBuilder.BuildDetailDto(major);
    }
}
