using Microsoft.EntityFrameworkCore;
using Taxonomy.Domain.Entities;
using Taxonomy.Application.Interfaces;
using Taxonomy.Infrastructure.Persistence.Context;

namespace Taxonomy.Infrastructure.Persistence.Repositories;

// Triển khai EF Core cho IMajorRepository quản lý truy vấn ngành học và cấu trúc khung chương trình đào tạo
public class MajorRepository : IMajorRepository
{
    private readonly TaxonomyDbContext _context;

    public MajorRepository(TaxonomyDbContext context)
    {
        _context = context;
    }

    // Tìm ngành học theo Id
    public async Task<Major?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Majors
            .FirstOrDefaultAsync(m => m.MajorId == id, cancellationToken);
    }

    // Lấy chi tiết ngành học theo Id kèm cơ sở đào tạo, chuyên ngành, khung chương trình và môn học
    public async Task<Major?> GetByIdWithRelationsAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Majors
            .AsNoTracking()
            .Include(m => m.CampusMajors)
                .ThenInclude(cm => cm.Campus)
            .Include(m => m.Specializations)
                .ThenInclude(s => s.Curricula)
                    .ThenInclude(c => c.CurriculumCourses)
                        .ThenInclude(cc => cc.Course)
            .FirstOrDefaultAsync(m => m.MajorId == id, cancellationToken);
    }

    // Tìm ngành học theo mã MajorCode (không phân biệt hoa thường)
    public async Task<Major?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Majors
            .FirstOrDefaultAsync(m => m.MajorCode.ToUpper() == normalizedCode, cancellationToken);
    }

    // Lấy chi tiết ngành học theo mã MajorCode kèm toàn bộ quan hệ phân cấp cơ sở và khung chương trình
    public async Task<Major?> GetByCodeWithRelationsAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Majors
            .AsNoTracking()
            .Include(m => m.CampusMajors)
                .ThenInclude(cm => cm.Campus)
            .Include(m => m.Specializations)
                .ThenInclude(s => s.Curricula)
                    .ThenInclude(c => c.CurriculumCourses)
                        .ThenInclude(cc => cc.Course)
            .FirstOrDefaultAsync(m => m.MajorCode.ToUpper() == normalizedCode, cancellationToken);
    }

    // Lấy danh sách ngành học có phân trang, lọc trạng thái và tìm kiếm theo mã/tên ngành
    public async Task<(IEnumerable<Major> Items, int TotalCount)> GetPagedListAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Majors.AsNoTracking();

        if (isActive.HasValue)
        {
            query = query.Where(m => m.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(m =>
                m.MajorCode.ToLower().Contains(term) ||
                m.MajorName.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    // Kiểm tra mã ngành đã tồn tại chưa (có thể loại trừ một Id khi cập nhật)
    public async Task<bool> ExistsCodeAsync(string code, long? excludeId = null, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await _context.Majors
            .AnyAsync(m => m.MajorCode.ToUpper() == normalizedCode &&
                           (!excludeId.HasValue || m.MajorId != excludeId.Value), cancellationToken);
    }

    // Kiểm tra ngành học còn liên kết với cơ sở, chuyên ngành hoặc khung chương trình nào không (chặn xóa)
    public async Task<bool> HasLinkedAssociationsAsync(long majorId, CancellationToken cancellationToken = default)
    {
        var hasCampusMajors = await _context.CampusMajors
            .AnyAsync(cm => cm.MajorId == majorId, cancellationToken);

        if (hasCampusMajors) return true;

        var hasSpecializations = await _context.Specializations
            .AnyAsync(s => s.MajorId == majorId, cancellationToken);

        if (hasSpecializations) return true;

        var hasCurricula = await _context.Curricula
            .AnyAsync(c => c.Specialization.MajorId == majorId, cancellationToken);

        return hasCurricula;
    }

    // Thêm mới thực thể Major vào DbContext
    public async Task AddAsync(Major major, CancellationToken cancellationToken = default)
    {
        await _context.Majors.AddAsync(major, cancellationToken);
    }

    // Đánh dấu cập nhật thực thể Major
    public void Update(Major major)
    {
        _context.Majors.Update(major);
    }

    // Đánh dấu xóa thực thể Major
    public void Delete(Major major)
    {
        _context.Majors.Remove(major);
    }

    // Lưu mọi thay đổi xuống cơ sở dữ liệu
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    // Thêm hoặc cập nhật môn học vào học kỳ của khung chương trình chuẩn thuộc ngành học
    public async Task AddCourseToCurriculumAsync(
        long majorId,
        short semesterNumber,
        string courseCode,
        string courseTitle,
        short credits,
        List<string>? prerequisites,
        bool isMandatory,
        CancellationToken cancellationToken = default)
    {
        var normCourseCode = courseCode.Trim().ToUpperInvariant();

        // 1. Đảm bảo ngành đã có khung chương trình hoạt động (tự tạo chuyên ngành & khung chuẩn nếu chưa có)
        var curriculum = await _context.Curricula
            .FirstOrDefaultAsync(c => c.Specialization.MajorId == majorId && c.IsActive, cancellationToken);

        if (curriculum == null)
        {
            var major = await _context.Majors.FirstOrDefaultAsync(m => m.MajorId == majorId, cancellationToken);
            var majorCode = major?.MajorCode ?? "STD";
            var majorName = major?.MajorName ?? "Standard";

            var specialization = await _context.Specializations
                .FirstOrDefaultAsync(s => s.MajorId == majorId, cancellationToken);

            if (specialization == null)
            {
                specialization = new Specialization
                {
                    MajorId = majorId,
                    SpecializationCode = $"{majorCode}_STD",
                    SpecializationName = $"{majorName} Standard",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                await _context.Specializations.AddAsync(specialization, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);
            }

            curriculum = new Curriculum
            {
                SpecializationId = specialization.SpecializationId,
                CurriculumCode = $"{majorCode}_ROADMAP",
                CurriculumName = $"{majorName} Standard Roadmap",
                EffectiveFromYear = (short)DateTime.UtcNow.Year,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await _context.Curricula.AddAsync(curriculum, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        // 2. Đảm bảo môn học tồn tại trong bảng Course và bổ sung ghi chú môn tiên quyết nếu có
        var courseNode = await _context.Courses
            .FirstOrDefaultAsync(cn => cn.CourseCode.ToUpper() == normCourseCode, cancellationToken);

        var prereqTag = (prerequisites != null && prerequisites.Count > 0)
            ? $"[Prereq: {string.Join(", ", prerequisites)}]"
            : string.Empty;

        if (courseNode == null)
        {
            courseNode = new CourseNode
            {
                CourseCode = normCourseCode,
                CourseName = courseTitle.Trim(),
                Description = prereqTag,
                CreditCount = credits,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await _context.Courses.AddAsync(courseNode, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
        else if (!string.IsNullOrEmpty(prereqTag) && (courseNode.Description == null || !courseNode.Description.Contains("Prereq:")))
        {
            courseNode.Description = string.IsNullOrWhiteSpace(courseNode.Description)
                ? prereqTag
                : $"{courseNode.Description} {prereqTag}";
            courseNode.UpdatedAt = DateTime.UtcNow;
        }

        // 3. Tạo mới hoặc cập nhật liên kết môn học trong bảng CurriculumCourses
        var existingLink = await _context.CurriculumCourses
            .FirstOrDefaultAsync(cc => cc.CurriculumId == curriculum.CurriculumId && cc.CourseId == courseNode.CourseId, cancellationToken);

        if (existingLink == null)
        {
            var newLink = new CurriculumCourse
            {
                CurriculumId = curriculum.CurriculumId,
                CourseId = courseNode.CourseId,
                SemesterNumber = semesterNumber,
                IsRequired = isMandatory,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await _context.CurriculumCourses.AddAsync(newLink, cancellationToken);
        }
        else
        {
            existingLink.SemesterNumber = semesterNumber;
            existingLink.IsRequired = isMandatory;
            existingLink.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    // Gỡ liên kết một môn học khỏi học kỳ trong khung chương trình của ngành
    public async Task<bool> RemoveCourseFromCurriculumAsync(
        long majorId,
        short semesterNumber,
        string courseCode,
        CancellationToken cancellationToken = default)
    {
        var normCourseCode = courseCode.Trim().ToUpperInvariant();

        var curriculum = await _context.Curricula
            .FirstOrDefaultAsync(c => c.Specialization.MajorId == majorId, cancellationToken);

        if (curriculum == null) return false;

        var courseNode = await _context.Courses
            .FirstOrDefaultAsync(cn => cn.CourseCode.ToUpper() == normCourseCode, cancellationToken);

        if (courseNode == null) return false;

        var link = await _context.CurriculumCourses
            .FirstOrDefaultAsync(cc => cc.CurriculumId == curriculum.CurriculumId &&
                                       cc.CourseId == courseNode.CourseId &&
                                       cc.SemesterNumber == semesterNumber, cancellationToken);

        if (link == null)
        {
            // Dự phòng: tìm liên kết theo CourseId ở bất kỳ học kỳ nào trong cùng khung chương trình
            link = await _context.CurriculumCourses
                .FirstOrDefaultAsync(cc => cc.CurriculumId == curriculum.CurriculumId &&
                                           cc.CourseId == courseNode.CourseId, cancellationToken);
        }

        if (link != null)
        {
            _context.CurriculumCourses.Remove(link);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        return false;
    }
}
