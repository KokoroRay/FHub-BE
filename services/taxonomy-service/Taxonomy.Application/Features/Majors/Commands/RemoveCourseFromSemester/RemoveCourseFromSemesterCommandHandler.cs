using MediatR;
using Taxonomy.Application.Common;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.RemoveCourseFromSemester;

// Handler xử lý gỡ môn học khỏi học kỳ của ngành học
public class RemoveCourseFromSemesterCommandHandler : IRequestHandler<RemoveCourseFromSemesterCommand, MajorDetailDto>
{
    private readonly IMajorRepository _majorRepository;

    public RemoveCourseFromSemesterCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDetailDto> Handle(RemoveCourseFromSemesterCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra ngành học tồn tại
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        // Gỡ liên kết môn học khỏi học kỳ; báo lỗi nếu không tìm thấy môn trong học kỳ đó
        var removed = await _majorRepository.RemoveCourseFromCurriculumAsync(
            request.MajorId,
            request.SemesterNumber,
            request.CourseCode,
            cancellationToken);

        if (!removed)
        {
            throw new NotFoundException(nameof(CourseNode), request.CourseCode);
        }

        // Tải lại thông tin ngành kèm quan hệ để trả về lộ trình mới nhất
        var updated = await _majorRepository.GetByIdWithRelationsAsync(request.MajorId, cancellationToken);
        return MajorCurriculumRoadmapBuilder.BuildDetailDto(updated!);
    }
}
