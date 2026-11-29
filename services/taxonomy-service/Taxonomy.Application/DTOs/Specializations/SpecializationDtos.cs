namespace Taxonomy.Application.DTOs.Specializations;

// DTO biểu diễn thông tin chuyên ngành hẹp (Specialization)
public class SpecializationDto
{
    public long SpecializationId { get; set; }
    public long MajorId { get; set; }
    public string MajorCode { get; set; } = string.Empty;
    public string MajorName { get; set; } = string.Empty;
    public string SpecializationCode { get; set; } = string.Empty;
    public string SpecializationName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int CurriculaCount { get; set; }
    public long? CreatedByStaffId { get; set; }
    public long? UpdatedByStaffId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

// DTO chi tiết chuyên ngành hẹp kèm thông tin ngành cha và danh sách khung chương trình liên kết
public class SpecializationDetailDto : SpecializationDto
{
    public IReadOnlyList<SpecializationCurriculumDto> Curricula { get; set; } = Array.Empty<SpecializationCurriculumDto>();
}

// DTO tóm tắt khung chương trình thuộc chuyên ngành hẹp
public class SpecializationCurriculumDto
{
    public long CurriculumId { get; set; }
    public string CurriculumCode { get; set; } = string.Empty;
    public string CurriculumName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public short EffectiveFromYear { get; set; }
    public short? EffectiveToYear { get; set; }
    public bool IsActive { get; set; }
    public int TotalCourses { get; set; }
}

// Payload yêu cầu tạo mới chuyên ngành hẹp
public record CreateSpecializationRequest(
    long MajorId,
    string SpecializationCode,
    string SpecializationName,
    string? Description = null,
    bool IsActive = true
);

// Payload yêu cầu cập nhật thông tin chuyên ngành hẹp hiện có
public record UpdateSpecializationRequest(
    string SpecializationName,
    string? Description = null,
    bool IsActive = true
);
