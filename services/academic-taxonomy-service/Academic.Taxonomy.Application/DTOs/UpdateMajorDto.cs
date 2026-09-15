using System.ComponentModel.DataAnnotations;

namespace Academic.Taxonomy.Application.DTOs;

public class UpdateMajorDto
{
    [Required]
    public int CampusId { get; set; }

    public string? MajorCode { get; set; }

    [Required]
    [MaxLength(255)]
    public string MajorName { get; set; } = string.Empty;

    public string? Description { get; set; }
}
