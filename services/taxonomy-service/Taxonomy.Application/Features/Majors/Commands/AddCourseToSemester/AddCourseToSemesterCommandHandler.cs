using MediatR;
using Taxonomy.Application.Common;
using Taxonomy.Application.DTOs.Majors;
using Taxonomy.Domain.Entities;
using Taxonomy.Domain.Exceptions;
using Taxonomy.Application.Interfaces;

namespace Taxonomy.Application.Features.Majors.Commands.AddCourseToSemester;

// Handler xử lý thêm môn học vào học kỳ của ngành học
public class AddCourseToSemesterCommandHandler : IRequestHandler<AddCourseToSemesterCommand, MajorDetailDto>
{
    private readonly IMajorRepository _majorRepository;

    public AddCourseToSemesterCommandHandler(IMajorRepository majorRepository)
    {
        _majorRepository = majorRepository;
    }

    public async Task<MajorDetailDto> Handle(AddCourseToSemesterCommand request, CancellationToken cancellationToken)
    {
        // Kiểm tra ngành học tồn tại
        var major = await _majorRepository.GetByIdAsync(request.MajorId, cancellationToken);
        if (major == null)
        {
            throw new NotFoundException(nameof(Major), request.MajorId);
        }

        // Kiểm tra số học kỳ nằm trong phạm vi 1..9 và mã môn không rỗng
        if (request.SemesterNumber < 1 || request.SemesterNumber > 9)
        {
            throw new ValidationException("Semester number must be between 1 and 9.");
        }

        if (string.IsNullOrWhiteSpace(request.CourseCode))
        {
            throw new ValidationException("Course code cannot be empty.");
        }

        // Gắn môn học vào khung chương trình của ngành ở học kỳ tương ứng
        await _majorRepository.AddCourseToCurriculumAsync(
            request.MajorId,
            request.SemesterNumber,
            request.CourseCode,
            string.IsNullOrWhiteSpace(request.CourseTitle) ? request.CourseCode : request.CourseTitle,
            request.Credits <= 0 ? (short)3 : request.Credits,
            request.Prerequisites,
            request.IsMandatory,
            cancellationToken);

        // Tải lại ngành kèm quan hệ để dựng MajorDetailDto mới nhất
        var updated = await _majorRepository.GetByIdWithRelationsAsync(request.MajorId, cancellationToken);
        return MajorCurriculumRoadmapBuilder.BuildDetailDto(updated!);
    }
}
